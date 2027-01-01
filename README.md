# RAM Cleaner & Standby Purger

[![Windows](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D6?style=flat&logo=windows)](https://github.com/ghostrager1990/RAM-Cleaner-Standby-Purger)
[![Framework](https://img.shields.io/badge/Framework-.NET%208%20WPF-512BD4?style=flat&logo=dotnet)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Release](https://img.shields.io/github/v/release/ghostrager1990/RAM-Cleaner-Standby-Purger?color=blue&style=flat)](https://github.com/ghostrager1990/RAM-Cleaner-Standby-Purger/releases)
[![Support Work](https://img.shields.io/badge/Support_Work-Razorpay-02042B?style=flat-square&logo=razorpay&logoColor=3395FF)](https://rzp.io/rzp/CT3Ryaq)

A lightweight, dark-themed Windows utility designed to monitor physical RAM and instantly reclaim unreleased working sets and cached standby lists via native NT kernel interfaces.

---

<p align="center">
  <img src="1.png" alt="RAM Cleaner Triggers & Startup Tab" width="600">
</p>

<details>
<summary><b>📸 View More Screenshots (Game Pause Exclusion List & Architecture)</b></summary>
<br>
<p align="center">
  <img src="2.png" alt="Exclusion List Game Pause Tab" width="48%">
  <img src="3.png" alt="About & Help Tab" width="48%">
</p>
</details>


## ✨ Features

* **⚡ Native NT Kernel Purging:** Direct invocation of `NtSetSystemInformation` with elevated token privileges to flush memory caches instantly.
* **📊 Real-time Memory Meter:** Color-coded physical RAM gauge (green `< 70%`, amber `70–84%`, red `>= 85%`) tracking live load percentage, used/total capacity, and **exact RAM freed** after every flush.
* **🎯 Granular Flush Controls:**
  * **Working Sets:** Trims idle memory pages across user-mode processes.
  * **Modified Page List:** Forces dirty cache writeback to disk.
  * **Standby List (Priority 0):** Evicts only low-priority cached memory.
  * **Standby List (All):** Fully purges the standby cache for maximum free RAM.
* **⏱️ Automation Triggers:** Configurable threshold (with a 60s cooldown to prevent thrashing) and interval timer flushes (15m, 30m, 1h, 2h).
* **🎮 Game Pause / Exclusion List:** Suspends scheduled and threshold cleanups when user-defined games or heavy applications are running—supports Explorer `.exe` browsing, `Enter` to add, and `Delete` to remove.
* **🚀 Silent Elevated Startup & Single-Instance Guard:** Uses Windows Task Scheduler (`/RL HIGHEST`, with `HKCU\...\Run` fallback) for silent tray startup on login, and prevents launching duplicate instances.
* **🪟 Low Overhead Tray Service:** Cohesive dark theme, live RAM usage tray tooltip, and quick context-menu flush actions.

---

## 🚀 Download & Installation

1. Visit the **[Releases](https://github.com/ghostrager1990/RAM-Cleaner-Standby-Purger/releases)** section and download one of the builds:
   * **`RamCleaner-v1.1.0-win-x64-slim.zip` (~485 KB):** Recommended if you already have **.NET 8 Desktop Runtime** installed.
   * **`RamCleaner-v1.1.0-win-x64.zip` (~66 MB):** Self-contained standalone build (no .NET install required).
2. Extract the archive anywhere on your system.
3. Launch `RamCleaner.exe` (Run as Administrator is requested automatically via manifest for kernel memory privileges).

---

## ⚠️ Performance Note for Gamers

Flushing RAM does **not** crash active games. However, clearing caches mid-game may introduce brief frame hitching or micro-stutters while evicted textures reload from storage. 

**Recommended Practice:**
1. Run **Clean All RAM Lists Now** prior to launching your game session.
2. Add your game executable (e.g., `game.exe`) into the **Exclusion List (Game Pause)** tab.

---

## ☕ Support Development

If you find **RAM Cleaner & Standby Purger** helpful and would like to support ongoing updates and maintenance:

* 🇮🇳 **Support via UPI / Cards:** [Donate via Razorpay](https://rzp.io/rzp/CT3Ryaq)  
  *(Note: This link currently accepts **Indian domestic payment methods only** [UPI, GPay, PhonePe, Paytm, domestic cards/netbanking]. International payments cannot be accepted at this time.)*

---

## 📄 License & Credits

* Licensed under the **[MIT License](LICENSE)**.
* **H.NotifyIcon.Wpf:** Copyright © HavenDV (MIT License).
* Developed by **Stanorius**.
