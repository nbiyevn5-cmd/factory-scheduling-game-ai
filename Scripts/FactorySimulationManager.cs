using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FactorySchedulingAI
{
    public class FactorySimulationManager : MonoBehaviour
    {
        [Header("Senaryo & Politika Ayarları")]
        public LoadScenario scenario = LoadScenario.Medium;
        public DispatchPolicyType policy = DispatchPolicyType.PPO;
        public int randomSeed = 42;
        public float speedMultiplier = 1f;
        public bool isRunning = false;

        [Header("Canlı Durum")]
        public float currentTime = 0f;
        public float cumulativeReward = 0f;
        public List<Machine> machines = new List<Machine>();
        public List<Job> jobs = new List<Job>();
        public List<GanttEntry> ganttLog = new List<GanttEntry>();

        private System.Random rng;
        private float mtbfHours = 250f;
        private float timeStep = 0.5f;
        private float accumulator = 0f;
        private float previousTardiness = 0f;

        void Start()
        {
            ResetSimulation();
        }

        void Update()
        {
            if (!isRunning) return;
            accumulator += Time.deltaTime * speedMultiplier;
            while (accumulator >= 0.1f)
            {
                accumulator -= 0.1f;
                StepSimulation();
            }
        }

        public void SetScenario(int scenarioIndex)
        {
            scenario = (LoadScenario)scenarioIndex;
            ResetSimulation();
        }

        public void SetPolicy(int policyIndex)
        {
            policy = (DispatchPolicyType)policyIndex;
            ResetSimulation();
        }

        public void SetSpeed(float multiplier)
        {
            speedMultiplier = multiplier;
        }

        public void TogglePlayPause()
        {
            isRunning = !isRunning;
        }

        public void ResetSimulation()
        {
            isRunning = false;
            currentTime = 0f;
            cumulativeReward = 0f;
            previousTardiness = 0f;
            accumulator = 0f;
            rng = new System.Random(randomSeed);

            machines.Clear();
            jobs.Clear();
            ganttLog.Clear();

            int machineCount = 10;
            int jobCount = 60;
            switch (scenario)
            {
                case LoadScenario.Low:
                    machineCount = 5; jobCount = 30; mtbfHours = 500f;
                    break;
                case LoadScenario.Medium:
                    machineCount = 10; jobCount = 60; mtbfHours = 250f;
                    break;
                case LoadScenario.High:
                    machineCount = 15; jobCount = 100; mtbfHours = 100f;
                    break;
            }

            for (int i = 0; i < machineCount; i++)
            {
                machines.Add(new Machine
                {
                    id = i,
                    name = $"M-{i + 1}",
                    state = MachineState.Idle
                });
            }

            for (int j = 0; j < jobCount; j++)
            {
                float arrival = (float)(rng.NextDouble() * (jobCount * 0.45));
                float proc = 3f + (float)(rng.NextDouble() * 8f);
                float due = arrival + proc + 5f + (float)(rng.NextDouble() * 14f);
                jobs.Add(new Job
                {
                    id = j + 1,
                    jobType = rng.Next(0, 4),
                    arrivalTime = arrival,
                    processingTime = proc,
                    remainingTime = proc,
                    dueDate = due
                });
            }
        }

        public void StepSimulation()
        {
            if (jobs.All(j => j.isCompleted))
            {
                isRunning = false;
                return;
            }

            currentTime += timeStep;
            float setupDelta = 0f;
            int busyCount = 0;
            int idleCount = 0;

            foreach (var m in machines)
            {
                // Rastgele makine arızası (MTBF)
                if (m.state == MachineState.Working && rng.NextDouble() < (timeStep / mtbfHours))
                {
                    m.state = MachineState.Broken;
                    m.breakdownTimer = 2f + (float)(rng.NextDouble() * 4f);
                    m.lastDecisionReason = "Beklenmeyen makine arızası";
                }

                if (m.state == MachineState.Broken)
                {
                    m.breakdownTimer -= timeStep;
                    m.totalBrokenTime += timeStep;
                    LogGantt(m.id, m.currentJob != null ? m.currentJob.id : -1, MachineState.Broken);
                    if (m.breakdownTimer <= 0f)
                    {
                        m.state = m.currentJob != null ? MachineState.Working : MachineState.Idle;
                        m.lastDecisionReason = "Arıza giderildi";
                    }
                    continue;
                }

                if (m.state == MachineState.Idle)
                {
                    var selected = SchedulingPolicies.SelectJob(policy, m, jobs, currentTime, out string reason);
                    m.lastDecisionReason = reason;

                    if (selected != null)
                    {
                        selected.isAssigned = true;
                        selected.assignedMachineId = m.id;
                        selected.startTime = currentTime;
                        m.currentJob = selected;

                        float setup = SchedulingPolicies.GetSetupDuration(m.lastJobType, selected.jobType);
                        if (setup > 0f)
                        {
                            m.state = MachineState.Setup;
                            m.setupTimer = setup;
                        }
                        else
                        {
                            m.state = MachineState.Working;
                        }
                    }
                    else
                    {
                        m.totalIdleTime += timeStep;
                        idleCount++;
                        LogGantt(m.id, -1, MachineState.Idle);
                    }
                }
                else if (m.state == MachineState.Setup)
                {
                    m.setupTimer -= timeStep;
                    m.totalSetupTime += timeStep;
                    setupDelta += timeStep;
                    LogGantt(m.id, m.currentJob.id, MachineState.Setup);
                    if (m.setupTimer <= 0f)
                    {
                        m.state = MachineState.Working;
                        m.lastJobType = m.currentJob.jobType;
                    }
                }
                else if (m.state == MachineState.Working)
                {
                    m.currentJob.remainingTime -= timeStep;
                    m.totalBusyTime += timeStep;
                    busyCount++;
                    LogGantt(m.id, m.currentJob.id, MachineState.Working);

                    if (m.currentJob.remainingTime <= 0f)
                    {
                        m.currentJob.remainingTime = 0f;
                        m.currentJob.isCompleted = true;
                        m.currentJob.finishTime = currentTime;
                        m.lastJobType = m.currentJob.jobType;
                        m.currentJob = null;
                        m.state = MachineState.Idle;
                    }
                }
            }

            float currentTardiness = jobs.Sum(j => j.GetTardiness(currentTime));
            float tardinessDelta = Math.Max(0f, currentTardiness - previousTardiness);
            previousTardiness = currentTardiness;

            float utilRatio = machines.Count > 0 ? (float)busyCount / machines.Count : 0f;
            float idleRatio = machines.Count > 0 ? (float)idleCount / machines.Count : 0f;
            cumulativeReward += SchedulingPolicies.CalculateStepReward(tardinessDelta, setupDelta, utilRatio, idleRatio);
        }

        private void LogGantt(int machineId, int jobId, MachineState state)
        {
            ganttLog.Add(new GanttEntry
            {
                machineId = machineId,
                jobId = jobId,
                startTime = currentTime - timeStep,
                endTime = currentTime,
                state = state
            });
        }

        public KPISnapshot GetKPI()
        {
            float totalBusy = machines.Sum(m => m.totalBusyTime);
            float totalCap = Math.Max(0.01f, machines.Count * currentTime);
            return new KPISnapshot
            {
                makespan = currentTime,
                totalTardiness = jobs.Sum(j => j.GetTardiness(currentTime)),
                utilizationPercent = (totalBusy / totalCap) * 100f,
                totalSetupTime = machines.Sum(m => m.totalSetupTime),
                lateJobCount = jobs.Count(j => j.GetTardiness(currentTime) > 0.01f),
                completedJobCount = jobs.Count(j => j.isCompleted),
                totalJobCount = jobs.Count,
                cumulativeReward = cumulativeReward
            };
        }
    }
}
