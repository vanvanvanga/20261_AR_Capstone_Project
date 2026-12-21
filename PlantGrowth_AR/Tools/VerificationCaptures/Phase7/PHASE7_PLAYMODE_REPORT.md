# PlantGrowth AR — Phase 7 Play Mode Regression Report

- **Executed:** `2026-12-21 17:28:33`

| ID | Regression | Status | Details |
| --- | --- | :---: | --- |
| `R1` | Startup hygiene (ScanOverlay only, 0 modals, 0 legacy) | **PASS** | Clean startup confirmed. |
| `R2` | Rule #2 SoftLocked Quiz tap emits toast | **PASS** | Save 1 condition first to unlock Quiz |
| `R3` | Playback speed, FAB SoftLock, Conditions Cancel/Done | **PASS** | speed=True, locked=True, draft=True, done=True |
| `R4` | Day 5 Snap-to-Gallery fly-in saves result | **PASS** | inFlight=False, saved=1, waited=0.53s |
| `R5` | 5/5 Hotspots delays celebration until callout close | **PASS** | held=True, fired=True |
| `R6` | Gallery, Compare full labels & long-press confirm | **PASS** | tabGal=True, tabCmpHidden=True, fullNames=True, delDlg=True |
| `R7` | Quiz confirm, HardDisabled & 2.35s timer cancel/fire | **PASS** | exitDlg=True, hardDisabled=True, cancelled=True, mastery235=True |
| `R8` | Progress 100%, JSON persistence & Reset All confirm | **PASS** | pct100=True, json=True, dlg=True, reset=True |
| `R9` | Rule #4 TrackingLost & SystemModal cycle | **PASS** | lostNonBlk=True, req=True, denied=True, exited=True, reopen=True |

**Summary:** `9/9` regressions passed (`0` failed).
