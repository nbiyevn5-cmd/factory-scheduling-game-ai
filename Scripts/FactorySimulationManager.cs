using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FactorySchedulingAI
{
    public class FactorySimulationManager : MonoBehaviour
    {
        [Header("Simulasyon Ayarlari")]
        public PolicyType CurrentPolicy = PolicyType.PPO;
        public LoadScenario CurrentScenario = LoadScenario.MediumLoad;
        public bool IsRunning = false;
        public float SimulationSpeed = 1.0f; // 1x, 2x, 4x
        public int RandomSeed = 42;
        public int MachineCount = 5;

        [Header("Durum Bilgileri")]
        public float SimulationTime = 0f;
        public int BreakdownCount = 0;
        public List<Machine> Machines = new List<Machine>();
        public List<Job> JobQueue = new List<Job>();
        public List<Job> CompletedJobs = new List<Job>();
        public List<GanttEntry> GanttLog = new List<GanttEntry>();

        private readonly string[] _jobTypes = { "A", "B", "C", "D" };
        private int _nextJobId = 1;
        private int _totalSpawnedJobs = 0;
        private System.Random _rng;

        private void Awake()
        {
            ResetSimulation();
        }

        private void Update()
        {
            if (!IsRunning) return;
            StepSimulation(Time.deltaTime * SimulationSpeed);
        }

        public void ResetSimulation()
        {
            _rng = new System.Random(RandomSeed);
            SimulationTime = 0f;
            BreakdownCount = 0;
            _nextJobId = 1;
            _totalSpawnedJobs = 0;
            JobQueue.Clear();
            CompletedJobs.Clear();
            GanttLog.Clear();
            Machines.Clear();

            float baseMtbf = CurrentScenario == LoadScenario.HighBreakdown ? 55f : 120f;
            for (int i = 0; i < MachineCount; i++)
            {
                Machines.Add(new Machine
                {
                    MachineId = i + 1,
                    Name = $"M{i + 1}",
                    State = MachineState.Idle,
                    SpeedFactor = 0.85f + (i * 0.08f),
                    MTBF = baseMtbf + (i * 12f),
                    MTTR = CurrentScenario == LoadScenario.HighBreakdown ? 18f : 12f,
                    TimeUntilNextBreakdown = baseMtbf * (0.6f + (float)_rng.NextDouble() * 0.8f)
                });
            }

            int totalJobs = CurrentScenario switch
            {
                LoadScenario.LowLoad => 50,
                LoadScenario.MediumLoad => 75,
                LoadScenario.HighLoad => 110,
                LoadScenario.HighBreakdown => 60,
                _ => 50
            };

            float interArrival = CurrentScenario == LoadScenario.HighLoad ? 1.1f : 1.7f;
            for (int i = 0; i < totalJobs; i++)
            {
                SpawnJob(i * interArrival);
            }
        }

        private void SpawnJob(float arrival)
        {
            string type = _jobTypes[_rng.Next(_jobTypes.Length)];
            float proc = 6f + (float)_rng.NextDouble() * 14f;
            float slack = CurrentScenario == LoadScenario.HighLoad ? 14f : 26f;
            bool isUrgent = _rng.NextDouble() < 0.12;

            var eligible = new List<int>();
            for (int m = 1; m <= MachineCount; m++)
            {
                if (_rng.NextDouble() > 0.15 || eligible.Count < 2)
                    eligible.Add(m);
            }

            var job = new Job
            {
                JobId = _nextJobId++,
                JobType = type,
                ArrivalTime = arrival,
                ProcessingTime = proc,
                DueDate = arrival + proc + (isUrgent ? slack * 0.5f : slack) + (float)_rng.NextDouble() * 10f,
                Priority = isUrgent ? 3 : _rng.Next(1, 3),
                IsUrgent = isUrgent,
                EligibleMachines = eligible
            };

            JobQueue.Add(job);
            _totalSpawnedJobs++;
        }

        public float GetSetupTime(string lastType, string nextType)
        {
            if (string.IsNullOrEmpty(lastType) || lastType == nextType) return 0f;
            return 3.5f;
        }

        public void StepSimulation(float dt)
        {
            SimulationTime += dt;

            foreach (var m in Machines)
            {
                if (m.State == MachineState.Breakdown)
                {
                    m.TotalBreakdownTime += dt;
                    m.RemainingStateTime -= dt;
                    if (m.RemainingStateTime <= 0f)
                    {
                        m.State = m.CurrentJob != null ? MachineState.Processing : MachineState.Idle;
                        m.TimeUntilNextBreakdown = m.MTBF * (0.7f + (float)_rng.NextDouble() * 0.6f);
                    }
                    continue;
                }

                if (m.State == MachineState.Processing)
                {
                    m.TimeUntilNextBreakdown -= dt;
                    if (m.TimeUntilNextBreakdown <= 0f)
                    {
                        m.State = MachineState.Breakdown;
                        m.RemainingStateTime = m.MTTR;
                        BreakdownCount++;
                        continue;
                    }
                }

                if (m.State == MachineState.Setup)
                {
                    m.TotalSetupTime += dt;
                    m.RemainingStateTime -= dt;
                    if (m.RemainingStateTime <= 0f && m.CurrentJob != null)
                    {
                        m.State = MachineState.Processing;
                        m.RemainingStateTime = m.CurrentJob.ProcessingTime / m.SpeedFactor;
                    }
                }
                else if (m.State == MachineState.Processing)
                {
                    m.TotalBusyTime += dt;
                    m.RemainingStateTime -= dt;
                    if (m.RemainingStateTime <= 0f && m.CurrentJob != null)
                    {
                        m.CurrentJob.CompletionTime = SimulationTime;
                        CompletedJobs.Add(m.CurrentJob);
                        m.LastJobType = m.CurrentJob.JobType;
                        m.CurrentJob = null;
                        m.CompletedJobs++;
                        m.State = MachineState.Idle;
                    }
                }
            }

            while (SchedulingPolicies.SelectNextAction(CurrentPolicy, JobQueue, Machines, SimulationTime, GetSetupTime, out var job, out var machine, out var reason))
            {
                JobQueue.Remove(job);
                job.StartTime = SimulationTime;
                job.AssignedMachineId = machine.MachineId;
                machine.CurrentJob = job;
                machine.LastActionReason = reason;

                float setup = GetSetupTime(machine.LastJobType, job.JobType);
                if (setup > 0f)
                {
                    machine.State = MachineState.Setup;
                    machine.RemainingStateTime = setup;
                    GanttLog.Add(new GanttEntry { MachineId = machine.MachineId, JobId = job.JobId, JobType = job.JobType, StateLabel = "Setup", StartTime = SimulationTime, EndTime = SimulationTime + setup });
                }
                else
                {
                    float dur = job.ProcessingTime / machine.SpeedFactor;
                    machine.State = MachineState.Processing;
                    machine.RemainingStateTime = dur;
                    GanttLog.Add(new GanttEntry { MachineId = machine.MachineId, JobId = job.JobId, JobType = job.JobType, StateLabel = "Processing", StartTime = SimulationTime, EndTime = SimulationTime + dur });
                }
            }
        }

        public KPISnapshot GetSnapshot()
        {
            float totalTard = CompletedJobs.Count > 0 ? CompletedJobs.Sum(j => j.Tardiness) : 0f;
            float avgTard = CompletedJobs.Count > 0 ? totalTard / CompletedJobs.Count : 0f;
            float onTime = CompletedJobs.Count > 0 ? (CompletedJobs.Count(j => j.Tardiness <= 0.01f) * 100f / CompletedJobs.Count) : 0f;
            float totalBusy = Machines.Sum(m => m.TotalBusyTime);
            float totalSetup = Machines.Sum(m => m.TotalSetupTime);
            float totalCap = Machines.Count * SimulationTime;
            float util = totalCap > 0f ? (totalBusy / totalCap) * 100f : 0f;
            float idle = Mathf.Max(0f, totalCap - totalBusy - totalSetup - Machines.Sum(m => m.TotalBreakdownTime));

            return new KPISnapshot
            {
                SimulationTime = SimulationTime,
                Policy = CurrentPolicy,
                Scenario = CurrentScenario,
                CompletedJobs = CompletedJobs.Count,
                TotalJobs = _totalSpawnedJobs,
                Makespan = CompletedJobs.Count > 0 ? CompletedJobs.Max(j => j.CompletionTime) : SimulationTime,
                AverageTardiness = avgTard,
                TotalTardiness = totalTard,
                OnTimeDeliveryRate = onTime,
                MachineUtilization = util,
                TotalSetupTime = totalSetup,
                TotalIdleTime = idle,
                BreakdownCount = BreakdownCount
            };
        }
    }
}
