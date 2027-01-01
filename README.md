<div align="center">

<img src="RamCleaner/RAMCleanerappicon.png" alt="RAM Cleaner Logo" width="76">

# RAM Cleaner & Standby Purger

**Reclaim idle RAM in one click. Keep your PC snappy.**

A lightweight, dark-themed Windows utility that monitors physical RAM and purges working sets, modified pages, and standby caches via native NT kernel APIs.

[![Release](https://img.shields.io/github/v/release/ghostrager1990/RAM-Cleaner-Standby-Purger?color=A6E3A1&style=flat-square&logo=github)](https://github.com/ghostrager1990/RAM-Cleaner-Standby-Purger/releases)
[![CI](https://img.shields.io/github/actions/workflow/status/ghostrager1990/RAM-Cleaner-Standby-Purger/build.yml?branch=main&style=flat-square&label=build)](https://github.com/ghostrager1990/RAM-Cleaner-Standby-Purger/actions)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=flat-square&logo=windows)](https://microsoft.com)
[![.NET](https://img.shields.io/badge/.NET-8.0%20WPF-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue?style=flat-square)](LICENSE)
[![Support Work](https://img.shields.io/badge/Support_Work-Razorpay-02042B?style=flat-square&logo=razorpay&logoColor=3395FF)](https://rzp.io/rzp/CT3Ryaq)

<br>

<img src="1.png" alt="RAM Cleaner Triggers & Startup Tab" width="520">

</div>

<details>
<summary><b>📸 More Screenshots (Game Pause Exclusion List & About)</b></summary>
<br>
<p align="center">
  <img src="2.png" alt="Exclusion List Game Pause Tab" width="48%">
  <img src="3.png" alt="About & Help Tab" width="48%">
</p>
</details>

---

## ✨ Highlights

| Feature | What It Gives You |
| :--- | :--- |
| **⚡ Native NT Kernel Purging** | Direct `NtSetSystemInformation` calls with verified `SeProfileSingleProcessPrivilege` / `SeIncreaseQuotaPrivilege` escalation. |
| **📊 Color-Coded Memory Gauge** | Live RAM bar (green `< 70%`, amber `70–84%`, red `>= 85%`) with **exact RAM freed** reported after every flush. |
| **🎯 Granular Flush Controls** | Target **Working Sets**, **Modified Page List**, **Standby List (Priority 0)**, **Standby List (All)**, or **Clean All** in one click. |
| **⏱️ Smart Automation** | Threshold auto-flush (with a 60s cooldown to prevent thrashing) and interval flushes (`15m`, `30m`, `1h`, `2h`). |
| **🎮 Game Pause / Exclusion List** | Suspends auto-flushes while listed games/apps run—supports Explorer `.exe` browsing, `Enter` to add, and `Delete` to remove. |
| **🚀 Silent Elevated Startup** | Registers via Windows Task Scheduler (`/SC ONLOGON /RL HIGHEST`, with `HKCU\...\Run` fallback) and blocks duplicate instances. |

---

## 🚀 Download & Run

Grab the latest build from **[Releases](https://github.com/ghostrager1990/RAM-Cleaner-Standby-Purger/releases)**:

| Package | Size | Best For |
| :--- | :--- | :--- |
| **`RamCleaner-v1.1.0-win-x64-slim.zip`** | ~485 KB | Recommended if you already have **.NET 8 Desktop Runtime** |
| **`RamCleaner-v1.1.0-win-x64.zip`** | ~66 MB | Standalone — **no `.NET 8` runtime required** |

1. Extract the zip anywhere on your PC.
2. Launch **`RamCleaner.exe`** (prompts for Administrator via manifest for kernel memory privileges).

> [!TIP]
> Flushing RAM won't crash running games, though purging mid-game can cause brief micro-stutter while assets reload. Run **Clean All** before launching—or add your game `.exe` to the **Exclusion List**.

> [!NOTE]
> **Windows SmartScreen warning?** Because this is a free, open-source solo project without a paid Authenticode certificate, Windows may show *"Windows protected your PC"* on first launch. Click **More info → Run anyway**—all release zips are built transparently from this source code by GitHub Actions, and you can scan any file on [VirusTotal](https://www.virustotal.com/) or build from source yourself.

---

## ☕ Support Development

If you find **RAM Cleaner & Standby Purger** helpful:

* 🇮🇳 **Support via UPI / Cards:** [Donate via Razorpay](https://rzp.io/rzp/CT3Ryaq)  
  *(Indian domestic payment methods only: UPI, GPay, PhonePe, Paytm, domestic cards/netbanking.)*

---

## 📄 License & Credits

* Licensed under the **[MIT License](LICENSE)**.
* **H.NotifyIcon.Wpf:** Copyright © HavenDV (MIT License).
* Developed by **Stanorius**.
