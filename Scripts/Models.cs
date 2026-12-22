using System;
using System.Collections.Generic;

namespace FactorySchedulingAI
{
    public enum MachineState
    {
        Idle,       // Turuncu (Boşta)
        Working,    // Yeşil (Çalışıyor)
        Setup,      // Mavi (Kurulumda)
        Broken      // Kırmızı (Arızalı)
    }

    public enum LoadScenario
    {
        Low,        // 5 Makine, 30 İş, MTBF = 500
        Medium,     // 10 Makine, 60 İş, MTBF = 250
        High        // 15 Makine, 100 İş, MTBF = 100
    }

    public enum DispatchPolicyType
    {
        FIFO,
        EDD,
        SPT,
        PPO
    }

    [Serializable]
    public class Job
    {
        public int id;
        public int jobType;             // Kurulum (setup) geçişi için iş türü
        public float arrivalTime;
        public float processingTime;
        public float remainingTime;
        public float dueDate;
        public float startTime = -1f;
        public float finishTime = -1f;
        public bool isCompleted;
        public bool isAssigned;
        public int assignedMachineId = -1;

        public float GetSlack(float currentTime)
        {
            return dueDate - currentTime - remainingTime;
        }

        public float GetTardiness(float currentTime)
        {
            float refTime = isCompleted ? finishTime : currentTime;
            return Math.Max(0f, refTime - dueDate);
        }
    }

    [Serializable]
    public class Machine
    {
        public int id;
        public string name;
        public MachineState state = MachineState.Idle;
        public int lastJobType = -1;
        public Job currentJob;
        public float setupTimer;
        public float breakdownTimer;
        public float totalBusyTime;
        public float totalSetupTime;
        public float totalIdleTime;
        public float totalBrokenTime;
        public string lastDecisionReason = "Beklemede";
    }

    [Serializable]
    public class GanttEntry
    {
        public int machineId;
        public int jobId;
        public float startTime;
        public float endTime;
        public MachineState state;
    }

    [Serializable]
    public class KPISnapshot
    {
        public float makespan;
        public float totalTardiness;
        public float utilizationPercent;
        public float totalSetupTime;
        public int lateJobCount;
        public int completedJobCount;
        public int totalJobCount;
        public float cumulativeReward;
    }
}
