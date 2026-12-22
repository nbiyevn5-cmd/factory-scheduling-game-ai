using UnityEngine;
using UnityEngine.UI;

namespace FactorySchedulingAI
{
    public class FactoryUIManager : MonoBehaviour
    {
        public FactorySimulationManager SimManager;
        public Image[] MachineStatusIndicators;
        public Text KpiSummaryText;
        public Text SelectedMachineText;

        private int _selectedMachineIndex = 0;

        private readonly Color _idleColor = new Color(0.18f, 0.72f, 0.42f);      // Yesil
        private readonly Color _busyColor = new Color(0.18f, 0.48f, 0.88f);      // Mavi
        private readonly Color _setupColor = new Color(0.95f, 0.58f, 0.12f);     // Turuncu
        private readonly Color _breakdownColor = new Color(0.86f, 0.22f, 0.22f); // Kirmizi

        public void SelectMachine(int index)
        {
            if (SimManager == null || index < 0 || index >= SimManager.Machines.Count) return;
            _selectedMachineIndex = index;
        }

        private void Update()
        {
            if (SimManager == null) return;

            for (int i = 0; i < SimManager.Machines.Count && i < MachineStatusIndicators.Length; i++)
            {
                var state = SimManager.Machines[i].State;
                MachineStatusIndicators[i].color = state switch
                {
                    MachineState.Idle => _idleColor,
                    MachineState.Processing => _busyColor,
                    MachineState.Setup => _setupColor,
                    MachineState.Breakdown => _breakdownColor,
                    _ => _idleColor
                };
            }

            if (KpiSummaryText != null)
            {
                var kpi = SimManager.GetSnapshot();
                KpiSummaryText.text =
                    $"Politika: {kpi.Policy} | Senaryo: {kpi.Scenario} | Hiz: {SimManager.SimulationSpeed:F0}x\n" +
                    $"Tamamlanan: {kpi.CompletedJobs}/{kpi.TotalJobs} | Makespan: {kpi.Makespan:F1}s\n" +
                    $"Toplam Gecikme: {kpi.TotalTardiness:F1}s | Zamaninda Teslim: %{kpi.OnTimeDeliveryRate:F1}\n" +
                    $"Kullanim: %{kpi.MachineUtilization:F1} | Setup: {kpi.TotalSetupTime:F1}s | Ariza: {kpi.BreakdownCount}";
            }

            if (SelectedMachineText != null && _selectedMachineIndex < SimManager.Machines.Count)
            {
                var m = SimManager.Machines[_selectedMachineIndex];
                string jobInfo = m.CurrentJob != null ? $"#{m.CurrentJob.JobId} (Tip {m.CurrentJob.JobType})" : "Yok";
                SelectedMachineText.text =
                    $"[{m.Name}] Durum: {m.State}\n" +
                    $"Aktif Is: {jobInfo} | Kalan: {m.RemainingStateTime:F1}s\n" +
                    $"Son Aksiyon: {m.LastActionReason}";
            }
        }
    }
}
