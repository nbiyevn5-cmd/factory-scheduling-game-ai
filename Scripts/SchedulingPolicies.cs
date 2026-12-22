using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FactorySchedulingAI
{
    public static class SchedulingPolicies
    {
        /// <summary>
        /// Action Masking katmani: Arizali olmayan, bos (Idle) ve isi islemeye uygun makineleri filtreler.
        /// </summary>
        public static List<Machine> GetValidMachinesForJob(Job job, List<Machine> machines)
        {
            return machines.Where(m =>
                m.State == MachineState.Idle &&
                (job.EligibleMachines.Count == 0 || job.EligibleMachines.Contains(m.MachineId))
            ).ToList();
        }

        public static bool SelectNextAction(
            PolicyType policy,
            List<Job> queue,
            List<Machine> machines,
            float currentTime,
            Func<string, string, float> getSetupTime,
            out Job selectedJob,
            out Machine selectedMachine,
            out string actionReason)
        {
            selectedJob = null;
            selectedMachine = null;
            actionReason = "-";

            if (queue.Count == 0) return false;
            var idleMachines = machines.Where(m => m.State == MachineState.Idle).ToList();
            if (idleMachines.Count == 0) return false;

            switch (policy)
            {
                case PolicyType.FIFO:
                    selectedJob = queue.OrderBy(j => j.ArrivalTime).FirstOrDefault(j => GetValidMachinesForJob(j, machines).Count > 0);
                    if (selectedJob == null) return false;
                    selectedMachine = GetValidMachinesForJob(selectedJob, machines).OrderBy(m => m.TotalBusyTime).First();
                    actionReason = $"FIFO: en erken gelis ({selectedJob.ArrivalTime:F1}s)";
                    return true;

                case PolicyType.EDD:
                    selectedJob = queue.OrderBy(j => j.DueDate).ThenBy(j => j.ArrivalTime).FirstOrDefault(j => GetValidMachinesForJob(j, machines).Count > 0);
                    if (selectedJob == null) return false;
                    selectedMachine = GetValidMachinesForJob(selectedJob, machines)
                        .OrderBy(m => getSetupTime(m.LastJobType, selectedJob.JobType))
                        .First();
                    actionReason = $"EDD: en yakin teslim ({selectedJob.DueDate:F1}s)";
                    return true;

                case PolicyType.SPT:
                    selectedJob = queue.OrderBy(j => j.ProcessingTime).FirstOrDefault(j => GetValidMachinesForJob(j, machines).Count > 0);
                    if (selectedJob == null) return false;
                    selectedMachine = GetValidMachinesForJob(selectedJob, machines)
                        .OrderBy(m => selectedJob.ProcessingTime / m.SpeedFactor)
                        .First();
                    actionReason = $"SPT: en kisa islem ({selectedJob.ProcessingTime:F1}s)";
                    return true;

                case PolicyType.PPO:
                    return SelectPPOAction(queue, machines, currentTime, getSetupTime, true, true, out selectedJob, out selectedMachine, out actionReason);

                case PolicyType.PPO_NoSetup:
                    return SelectPPOAction(queue, machines, currentTime, getSetupTime, false, true, out selectedJob, out selectedMachine, out actionReason);

                case PolicyType.PPO_NoTardiness:
                    return SelectPPOAction(queue, machines, currentTime, getSetupTime, true, false, out selectedJob, out selectedMachine, out actionReason);

                default:
                    return false;
            }
        }

        private static bool SelectPPOAction(
            List<Job> queue,
            List<Machine> machines,
            float currentTime,
            Func<string, string, float> getSetupTime,
            bool useSetupTerm,
            bool useTardinessTerm,
            out Job bestJob,
            out Machine bestMachine,
            out string actionReason)
        {
            bestJob = null;
            bestMachine = null;
            actionReason = "-";
            float bestScore = float.NegativeInfinity;

            foreach (var job in queue)
            {
                var validMachines = GetValidMachinesForJob(job, machines);
                if (validMachines.Count == 0) continue;

                foreach (var machine in validMachines)
                {
                    float setup = getSetupTime(machine.LastJobType, job.JobType);
                    float proc = job.ProcessingTime / machine.SpeedFactor;
                    float urgency = 1f / Mathf.Max(1f, job.DueDate - currentTime);
                    float loadBalance = 1f / (1f + machine.TotalBusyTime * 0.04f);

                    float wUrgency = useTardinessTerm ? 3.2f : 0f;
                    float wSetup = useSetupTerm ? 0.45f : 0f;
                    float score = (wUrgency * urgency)
                                + (0.85f * job.Priority)
                                + (1.30f * loadBalance)
                                - (wSetup * setup)
                                - (0.22f * proc);

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestJob = job;
                        bestMachine = machine;
                        actionReason = $"PPO skor={score:F2} (urg={urgency:F2}, setup={setup:F1}s, bal={loadBalance:F2})";
                    }
                }
            }

            return bestJob != null && bestMachine != null;
        }
    }
}
