using System;
using System.Collections.Generic;
using UnityEngine;

namespace FactorySchedulingAI
{
    public enum MachineState
    {
        Idle,       // Yesil: Bosta
        Processing, // Mavi: Isliyor
        Setup,      // Turuncu: Kurulum/Hazirlik
        Breakdown   // Kirmizi: Arizali (MTBF)
    }

    public enum PolicyType
    {
        FIFO,
        EDD,
        SPT,
        PPO,
        PPO_NoSetup,     // Ablation: setup cezasi kapali
        PPO_NoTardiness  // Ablation: gecikme/aciliyet terimi kapali
    }

    public enum LoadScenario
    {
        LowLoad,        // 50 is, nadir ariza
        MediumLoad,     // 75 is, dengeli MTBF
        HighLoad,       // 110 is, sik is gelisi
        HighBreakdown   // 60 is, dusuk MTBF (yuksek ariza)
    }

    [Serializable]
    public class Job
    {
        public int JobId;
        public string JobType;          // A, B, C, D
        public float ArrivalTime;
        public float ProcessingTime;
        public float DueDate;
        public int Priority;            // 1 (Dusuk) - 3 (Yuksek)
        public bool IsUrgent;
        public List<int> EligibleMachines = new List<int>();
        public float StartTime = -1f;
        public float CompletionTime = -1f;
        public int AssignedMachineId = -1;
        public bool IsCompleted => CompletionTime >= 0f;
        public float Tardiness => IsCompleted ? Mathf.Max(0f, CompletionTime - DueDate) : 0f;
    }

    [Serializable]
    public class Machine
    {
        public int MachineId;
        public string Name;
        public MachineState State = MachineState.Idle;
        public float SpeedFactor = 1.0f;
        public float MTBF = 120f;
        public float MTTR = 15f;
        public float TimeUntilNextBreakdown;
        public float RemainingStateTime;
        public string LastJobType = "";
        public string LastActionReason = "-";
        public Job CurrentJob;
        public float TotalBusyTime;
        public float TotalSetupTime;
        public float TotalBreakdownTime;
        public int CompletedJobs;
    }

    [Serializable]
    public class GanttEntry
    {
        public int MachineId;
        public int JobId;
        public string JobType;
        public string StateLabel; // Processing, Setup, Breakdown
        public float StartTime;
        public float EndTime;
    }

    [Serializable]
    public class KPISnapshot
    {
        public float SimulationTime;
        public PolicyType Policy;
        public LoadScenario Scenario;
        public int CompletedJobs;
        public int TotalJobs;
        public float Makespan;
        public float AverageTardiness;
        public float TotalTardiness;
        public float OnTimeDeliveryRate; // %
        public float MachineUtilization; // %
        public float TotalSetupTime;
        public float TotalIdleTime;
        public int BreakdownCount;
    }
}
