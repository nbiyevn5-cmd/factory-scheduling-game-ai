# AI-Based Factory Production Scheduling Game

**Ders:** BLM5026 – Bilgisayar Oyunlarında Yapay Zeka (Güz 2026)  
**Öğrenci:** Nihad Nabiyev (26435004016)  
**Öğretim Üyesi:** Doç. Dr. İzzet Fatih ŞENTÜRK

## Proje Özeti
Bu proje, dinamik iş gelişleri, makineler arası kurulum (setup) süreleri ve rastgele makine arızaları (MTBF) altında çalışan gerçek zamanlı bir **Esnek Atölye Çizelgeleme (FJSSP)** simülasyonudur.

### Uygulanan Yöntemler
- **FIFO** (First-In-First-Out)
- **EDD** (Earliest Due Date)
- **SPT** (Shortest Processing Time)
- **PPO / RL Sevk Ajanı** (Action Masking + bileşik ödül fonksiyonu)

## Dosya Yapısı
- `Scripts/Models.cs` — Job, Machine, MachineState, LoadScenario, GanttEntry ve KPISnapshot veri yapıları.
- `Scripts/SchedulingPolicies.cs` — FIFO, EDD, SPT, PPO politika seçimi ve Action Masking katmanı.
- `Scripts/FactorySimulationManager.cs` — Simülasyon döngüsü, MTBF arızaları, setup süreleri, Play/Pause/Step/Reset ve KPI hesaplayıcı.
- `Scripts/FactoryUIManager.cs` — Renk kodlu makine göstergeleri (Yeşil/Mavi/Turuncu/Kırmızı), canlı KPI paneli ve makine inceleme paneli.
- `index.html` — Kurulumsuz tarayıcı tabanlı canlı simülasyon demosu.

## Unity 6 Kurulum Adımları
1. Unity 6'da yeni bir **Universal 2D** projesi oluşturun.
2. `Scripts/` klasöründeki 4 C# dosyasını `Assets/Scripts/` içine kopyalayın.
3. Boş bir GameObject üzerine `FactorySimulationManager` ve `FactoryUIManager` bileşenlerini ekleyin.
4. UI Text ve Image alanlarını bağlayıp **File → Build Profiles → Windows (.exe)** üzerinden derleyin.
