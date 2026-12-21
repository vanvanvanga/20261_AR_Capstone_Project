# PlantGrowth AR — Phase 7 Automated QA Report

- **Generated:** `2026-12-21 17:22:52`
- **Mode:** `Full 204-Cell Audit + Representative Visual PNGs`
- **Active `UIScaleConfig.UseScriptFontScaleOverride`:** `True` (`EffectiveGlobalMultiplier = 1.50×`)
- **Baseline `referenceBaseFontSize`:** `44.0 uPx` (tested at `0.85× / 1.00× / 1.25×` = `37.4 / 44.0 / 55.0 uPx`)

## Scene Hygiene Audit (`AR_BeanTracking.unity`)

- Missing scripts: `0`
- Legacy `GrowthUICanvas` objects: `0`
- `PlantARHudCoordinator` count: `1`
- **Hygiene Result:** PASS

## 17-View × 3-Scale × 4-Profile Matrix Results

| Scale | Profile | Passed / 17 | Status |
| --- | --- | :---: | :---: |
| `085x` | `1280x2772_Full` | `17/17` | **PASS** |
| `085x` | `1280x2772_Notch3Btn` | `17/17` | **PASS** |
| `085x` | `1080x2340_Notch` | `17/17` | **PASS** |
| `085x` | `720x1280_Compact` | `16/17` | **FAIL** |
| `100x` | `1280x2772_Full` | `17/17` | **PASS** |
| `100x` | `1280x2772_Notch3Btn` | `17/17` | **PASS** |
| `100x` | `1080x2340_Notch` | `17/17` | **PASS** |
| `100x` | `720x1280_Compact` | `16/17` | **FAIL** |
| `125x` | `1280x2772_Full` | `17/17` | **PASS** |
| `125x` | `1280x2772_Notch3Btn` | `17/17` | **PASS** |
| `125x` | `1080x2340_Notch` | `17/17` | **PASS** |
| `125x` | `720x1280_Compact` | `16/17` | **FAIL** |

**Matrix Summary:** `201/204` cells passed (`3` failed, `52` PNGs written to `Tools/VerificationCaptures/Phase7/`).

### Matrix Failures
- `085x | 720x1280_Compact | 13_progress`: [Raycast] 'ResetAllProgressBtn' blocked by 'TabQuiz'.
- `100x | 720x1280_Compact | 13_progress`: [Raycast] 'ResetAllProgressBtn' blocked by 'TabQuiz'.
- `125x | 720x1280_Compact | 13_progress`: [Raycast] 'ResetAllProgressBtn' blocked by 'TabQuiz'.

## Audio & 15-Slot `UISoundCatalog` Audit

- Catalog asset: `Assets/UI/PlantGrowth/PlantGrowthUISounds.asset` (`masterVolume = 0.90`, `useCustomAudioOverrides = True`, `0/15` custom clips assigned).
- Custom override toggle matrix: `15/15` slots passed.

| Procedural Clip | Duration (s) | Peak | RMS | Result |
| --- | ---: | ---: | ---: | :---: |
| `snapClip` | 0.240 | 0.165 | 0.0131 | PASS |
| `correctClip` | 0.320 | 0.170 | 0.0417 | PASS |
| `wrongClip` | 0.300 | 0.155 | 0.0323 | PASS |
| `starEarnedClips[0]` | 0.300 | 0.157 | 0.0339 | PASS |
| `starEarnedClips[1]` | 0.300 | 0.167 | 0.0339 | PASS |
| `starEarnedClips[2]` | 0.300 | 0.169 | 0.0339 | PASS |
| `starEmptyClip` | 0.140 | 0.068 | 0.0161 | PASS |
| `tickClips[0]` | 0.080 | 0.107 | 0.0223 | PASS |
| `tickClips[1]` | 0.080 | 0.104 | 0.0223 | PASS |
| `tickClips[2]` | 0.080 | 0.108 | 0.0223 | PASS |
| `tickClips[3]` | 0.080 | 0.107 | 0.0223 | PASS |
| `tickClips[4]` | 0.080 | 0.107 | 0.0223 | PASS |
| `tickClips[5]` | 0.080 | 0.106 | 0.0223 | PASS |
| `tickClips[6]` | 0.080 | 0.107 | 0.0223 | PASS |
| `tickClips[7]` | 0.080 | 0.109 | 0.0223 | PASS |
| `tickLandingClip` | 0.240 | 0.145 | 0.0279 | PASS |
| `outOfLivesClip` | 0.960 | 0.176 | 0.0302 | PASS |
| `celebrationClip` | 0.680 | 0.238 | 0.0378 | PASS |

**Audio Result:** PASS (`21` checks passed, `0` failures).

