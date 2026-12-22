# AI-Based Factory Production Scheduling Game (v4 — Proje Teslimi)

**Ders:** BLM5026 – Bilgisayar Oyunlarında Yapay Zeka (Güz 2026)  
**Öğrenci:** Nihad Nabiyev (26435004016)  
**Öğretim Üyesi:** Doç. Dr. İzzet Fatih ŞENTÜRK  
**Sunum / Demo Videosu:** https://youtu.be/VIDEO_LINKIN *(YouTube'a Liste Dışı yükledikten sonra bağlantıyı güncelleyin)*

## Proje Özeti
Bu proje, dinamik iş gelişleri, makineler arası kurulum (setup) süreleri, makine uygunluk kısıtları ve rastgele makine arızaları (MTBF) altında çalışan gerçek zamanlı bir **Esnek Atölye Çizelgeleme (FJSSP)** simülasyonudur.

### Uygulanan Yöntemler ve Ablation
- **Baseline 1:** `FIFO` (First-In-First-Out)
- **Baseline 2:** `EDD` (Earliest Due Date) / `SPT` (Shortest Processing Time)
- **Zorunlu AI:** `PPO / RL Sevk Ajanı` (Action Masking + bileşik ödül fonksiyonu)
- **Ablation Varyantları:**
  - `PPO_NoSetup` (setup cezası kapalı)
  - `PPO_NoTardiness` (gecikme/aciliyet terimi kapalı)

### Game AI Connection (Oyun Yapay Zekası Bağlantısı)
Gerçek zamanlı strateji (RTS) ve fabrika/kaynak yönetimi oyunlarında yapay zeka birimleri, sürekli değişen harita durumunu gözlemleyerek sınırlı kaynakları (işçi, bina, üretim hattı) en verimli göreve atamak zorundadır. Bu projedeki **durum-eylem döngüsü (Algıla → Karar Ver → Eyle → Geri Bildirim Al)** ve **Action Masking** katmanı, oyunlardaki geçersiz hamleleri filtreleyen RL ajanlarının endüstriyel üretim çizelgelemeye doğrudan uyarlamasıdır.

## Dosya Yapısı
- `Scripts/Models.cs` — `Job`, `Machine`, `MachineState`, `LoadScenario`, `GanttEntry`, `KPISnapshot` veri yapıları.
- `Scripts/SchedulingPolicies.cs` — `FIFO`, `EDD`, `SPT`, `PPO` ve ablation politikaları ile Action Masking katmanı.
- `Scripts/FactorySimulationManager.cs` — 5 makine, 50–110 iş senaryoları, MTBF arızaları, setup süreleri, `1x/2x/4x` hız ve KPI hesaplayıcı.
- `Scripts/FactoryUIManager.cs` — Renk kodlu makine göstergeleri (Yeşil/Mavi/Turuncu/Kırmızı), seçili makine inceleme paneli ve canlı KPI özeti.
- `index.html` — Kurulumsuz tarayıcı tabanlı canlı simülasyon, Gantt çizelgesi, arıza bildirimleri, 10-seed ortalama ± standart sapma benchmark tablosu, bar grafikleri ve CSV dışa aktarım arayüzü.

## Çalıştırma ve Deneyleri Tekrar Üretme
1. **Canlı Demo:** `index.html` dosyasını herhangi bir modern tarayıcıda çift tıklayarak açın.
2. **Kontroller:** `Başlat/Duraklat`, `Adım (+2s)`, `Sıfırla` ve `1x / 2x / 4x` hız butonlarını kullanın.
3. **10-Seed Benchmark:** Üst çubuktan senaryoyu seçip **10-Seed Benchmark Çalıştır** butonuna basın (seed 101–110). Ardından **CSV İndir** ile sonuçları dışa aktarın.
