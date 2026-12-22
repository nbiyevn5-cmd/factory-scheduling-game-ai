using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FactorySchedulingAI
{
    public class FactoryUIManager : MonoBehaviour
    {
        public FactorySimulationManager sim;

        [Header("KPI Metin Alanları")]
        public Text makespanText;
        public Text tardinessText;
        public Text utilizationText;
        public Text setupText;
        public Text lateJobsText;
        public Text rewardText;

        [Header("Seçili Makine İnceleme Paneli")]
        public Text inspectorText;

        [Header("Renk Kodları")]
        public Color workingColor = new Color(0.18f, 0.72f, 0.42f);   // Yeşil
        public Color setupColor = new Color(0.20f, 0.50f, 0.85f);     // Mavi
        public Color idleColor = new Color(0.95f, 0.62f, 0.15f);      // Turuncu
        public Color brokenColor = new Color(0.85f, 0.22f, 0.22f);    // Kırmızı

        public List<Image> machineIndicators = new List<Image>();
        private int selectedMachineId = 0;

        void Update()
        {
            if (sim == null) return;

            var kpi = sim.GetKPI();
            if (makespanText) makespanText.text = $"Makespan: {kpi.makespan:F1} saat";
            if (tardinessText) tardinessText.text = $"Toplam Gecikme: {kpi.totalTardiness:F1} saat";
            if (utilizationText) utilizationText.text = $"Kullanım: %{kpi.utilizationPercent:F1}";
            if (setupText) setupText.text = $"Kurulum: {kpi.totalSetupTime:F1} saat";
            if (lateJobsText) lateJobsText.text = $"Geciken / Biten: {kpi.lateJobCount} / {kpi.completedJobCount}/{kpi.totalJobCount}";
            if (rewardText) rewardText.text = $"Ödül (Reward): {kpi.cumulativeReward:F1}";

            for (int i = 0; i < machineIndicators.Count && i < sim.machines.Count; i++)
            {
                machineIndicators[i].color = GetStateColor(sim.machines[i].state);
            }

            if (inspectorText && selectedMachineId >= 0 && selectedMachineId < sim.machines.Count)
            {
                var m = sim.machines[selectedMachineId];
                string jobInfo = m.currentJob != null ? $"İş #{m.currentJob.id} (Kalan: {m.currentJob.remainingTime:F1}s)" : "Yok";
                inspectorText.text =
                    $"<b>{m.name}</b> | Durum: {m.state}\n" +
                    $"Mevcut İş: {jobInfo}\n" +
                    $"Karar Gerekçesi: {m.lastDecisionReason}";
            }
        }

        public void SelectMachine(int machineId)
        {
            selectedMachineId = machineId;
        }

        private Color GetStateColor(MachineState state)
        {
            switch (state)
            {
                case MachineState.Working: return workingColor;
                case MachineState.Setup: return setupColor;
                case MachineState.Broken: return brokenColor;
                default: return idleColor;
            }
        }
    }
}
