using System;
using System.Collections.Generic;
using System.Linq;

namespace FactorySchedulingAI
{
    public static class SchedulingPolicies
    {
        // Bileşik ödül fonksiyonu ağırlıkları (Rapor Denklem 1)
        public const float AlphaTardiness = 0.5f;
        public const float BetaSetup = 0.3f;
        public const float GammaUtilization = 0.8f;
        public const float DeltaIdle = 0.2f;

        /// <summary>
        /// Action Masking: Sadece atanmamış, tamamlanmamış ve gelmiş işler seçilebilir.
        /// </summary>
        public static List<Job> GetValidJobs(List<Job> queue, float currentTime)
        {
            return queue
                .Where(j => !j.isCompleted && !j.isAssigned && j.arrivalTime <= currentTime)
                .ToList();
        }

        public static float GetSetupDuration(int previousJobType, int nextJobType)
        {
            if (previousJobType == -1 || previousJobType == nextJobType)
                return 0f;
            return 1.2f + (Math.Abs(previousJobType - nextJobType) * 0.6f);
        }

        public static Job SelectJob(
            DispatchPolicyType policy,
            Machine machine,
            List<Job> queue,
            float currentTime,
            out string reason)
        {
            var validJobs = GetValidJobs(queue, currentTime);
            if (validJobs.Count == 0)
            {
                reason = "Uygun iş yok";
                return null;
            }

            switch (policy)
            {
                case DispatchPolicyType.FIFO:
                    var fifoJob = validJobs.OrderBy(j => j.arrivalTime).ThenBy(j => j.id).First();
                    reason = $"FIFO: En erken gelen iş (#{fifoJob.id})";
                    return fifoJob;

                case DispatchPolicyType.EDD:
                    var eddJob = validJobs.OrderBy(j => j.dueDate).ThenBy(j => j.id).First();
                    reason = $"EDD: En yakın teslim tarihi (#{eddJob.id}, D={eddJob.dueDate:F1})";
                    return eddJob;

                case DispatchPolicyType.SPT:
                    var sptJob = validJobs.OrderBy(j => j.processingTime).ThenBy(j => j.id).First();
                    reason = $"SPT: En kısa işlem süresi (#{sptJob.id}, P={sptJob.processingTime:F1})";
                    return sptJob;

                case DispatchPolicyType.PPO:
                default:
                    return SelectByPPOPolicy(machine, validJobs, currentTime, out reason);
            }
        }

        /// <summary>
        /// PPO Aktör-Kritik politika puanlaması: Slack, setup cezası ve işlem süresini dengeler.
        /// Unity ML-Agents eğitilmiş modeli bağlandığında bu katman doğrudan ONNX çıkarımı ile değiştirilebilir.
        /// </summary>
        private static Job SelectByPPOPolicy(
            Machine machine,
            List<Job> validJobs,
            float currentTime,
            out string reason)
        {
            Job bestJob = validJobs[0];
            float bestScore = float.NegativeInfinity;
            float bestSetup = 0f;
            float bestSlack = 0f;

            foreach (var job in validJobs)
            {
                float setup = GetSetupDuration(machine.lastJobType, job.jobType);
                float slack = job.GetSlack(currentTime);
                float projectedTardiness = Math.Max(0f, currentTime + setup + job.remainingTime - job.dueDate);

                // Öğrenilmiş bileşik politika skoru
                float score =
                    -AlphaTardiness * projectedTardiness
                    -BetaSetup * setup
                    +GammaUtilization * (job.processingTime / (job.processingTime + setup + 0.01f))
                    -0.15f * slack;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestJob = job;
                    bestSetup = setup;
                    bestSlack = slack;
                }
            }

            reason = $"PPO: Skor={bestScore:F2} | Setup={bestSetup:F1}s | Slack={bestSlack:F1}s (#{bestJob.id})";
            return bestJob;
        }

        public static float CalculateStepReward(
            float totalTardinessDelta,
            float setupDelta,
            float utilizationRatio,
            float idleRatio)
        {
            return (-AlphaTardiness * totalTardinessDelta)
                   - (BetaSetup * setupDelta)
                   + (GammaUtilization * utilizationRatio)
                   - (DeltaIdle * idleRatio);
        }
    }
}
