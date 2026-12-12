<div align="center">

# BozjaKR · 보즈야 전선 도우미 KR

`Dalamud API 15`　`Experimental`　`/bzkr`

[플러그인 목록](../../README.md)　·　[한국어](#한국어)　·　[English](#english)

</div>

---

## 한국어

[설치](#설치) · [사용 방법](#사용-방법) · [명령어](#명령어) · [문의](#문의)

보즈야 남부전선과 자트노르 고원에서 돌발을 반복할 때 쓸 수 있는 **BozjaKR 0.3.0**을 공개합니다.

이번 버전은 돌발 사이를 이동하다가 갑자기 멈추거나 방향을 바꾸는 문제를 줄이는 데 집중했습니다.

주로 돌고 싶은 구역을 하나 골라 두면 그 안에서 가까운 돌발을 찾아 이동합니다. 다른 구역에 긴급 교전이 뜨면 신청하고, 교전이 끝난 뒤에는 처음 선택한 구역으로 돌아오도록 만들었습니다. BOCCHI는 따로 설치하지 않아도 됩니다.

> [!IMPORTANT]
> 한국용 Dalamud API 15로 빌드한 **시험판**입니다. 실제 게임에서 이동 경로, 긴급 교전 신청·입장, 데존 후 복귀까지는 아직 확인하지 못했습니다. 처음에는 모집창과 캐릭터의 움직임을 함께 확인해 주세요.
>
> **창을 닫아도 계속 작동합니다.** 멈추려면 `/bzkr stop`을 입력하세요.

### 0.3.0 변경 사항

- 이동 중에는 기존 경로를 따라갑니다. 새 우회 경로가 늦게 도착해서 되돌아가야 하거나, 피하려던 몹이 이미 지나갔다면 새 경로를 버립니다.
- 긴 거리는 탈것으로 이동하고 돌발 근처에서 내립니다. 직접 타고 싶다면 **장거리 자동 탑승**을 꺼 주세요.
- **돌발 선택 및 제외 목록**에서 신규 돌발의 최대 진행률과 최소 남은 시간을 바꿀 수 있습니다. 기본값은 85%와 60초입니다. 이미 참가한 돌발은 끝까지 진행합니다.
- 길이 막혀도 계속 같은 곳으로 가지 않도록 정체가 이어지면 최대 두 번 경로를 다시 요청하고, 실패한 돌발은 60초 동안 건너뜁니다. 계속 빼고 싶은 돌발은 **현재 돌발 제외**를 눌러 주세요.

### 주요 기능

| 기능 | 동작 |
| --- | --- |
| **일반 돌발** | 현재 참여 중인 돌발에 속한 적만 대상으로 고릅니다. RSR은 Henched로 유지해 몹이 바뀔 때마다 껐다 켜지 않도록 했습니다. |
| **긴급 교전** | 모집을 감지하면 바로 신청하고, 입장 시간이 10초 남았을 때 입장을 시도합니다. 입장하면 RSR Auto로 전환합니다. 일기토와 공략전은 제외했습니다. |
| **구역 복귀** | 다른 구역에서 긴급 교전을 마쳤을 때 작동합니다. 전투가 풀리면 데존을 쓰고 처음 지정한 에테라이트로 이동을 시도합니다. |
| **일반 몹 우회** | 이동 경로에 있는 적을 돌아가는 기능입니다. 기본 반경은 16m입니다. 너무 멀리 돌아가면 값을 줄여 보세요. 0으로 설정하면 꺼집니다. |

### 설치

먼저 [Rotation Solver Reborn(RSR)](https://github.com/FFXIV-CombatReborn/RotationSolverReborn), [vnavmesh](https://github.com/awgil/ffxiv_navmesh), [Lifestream](https://github.com/NightmareXIV/Lifestream)을 설치해 주세요.

1. `/xlsettings` → **실험적 기능**에서 아래 저장소를 추가하고 체크한 뒤 저장합니다. 로그미믹을 같은 주소로 설치했다면 바로 2번으로 넘어가세요.

   ```text
   https://raw.githubusercontent.com/Beneficial-Pea/DalamudPlugins/main/pluginmaster.json
   ```

2. `/xlplugins`에서 **보즈야 전선 도우미 KR**을 검색해 설치합니다. 개발 플러그인으로 쓰던 버전이 있다면 먼저 비활성화해 주세요.
3. `/bzkr`을 열고 **연동 점검**을 누릅니다. 누락된 항목이 나오면 해당 플러그인의 설치 상태와 버전을 확인해 주세요.

### 사용 방법

1. RSR을 Off로 두고, RSR 자동 시작과 다른 자동 전투·이동 기능을 꺼 주세요. **주변 일반 몹까지 맞는다면** RSR의 광역기 설정도 확인하세요. 지원 버전에서는 `/rotation Settings AoEType Off`로 끌 수 있습니다. 이 설정은 긴급 교전에도 적용됩니다.
2. 보즈야 남부전선이나 자트노르 고원에 들어가 `/bzkr`을 엽니다.
3. **해금한 에테라이트 버튼을 누르면 바로 시작합니다.** 보즈야 2구역은 동쪽과 서쪽 중 원하는 거점을 고를 수 있습니다.
4. 종료할 때는 창에서 **중지**를 누르거나 `/bzkr stop`을 입력합니다. 이미 접수된 교전 신청이나 Lifestream 전송은 취소되지 않습니다.

### 명령어

| 명령어 | 기능 |
| --- | --- |
| `/bzkr` | 설정 창 열기·닫기 |
| `/bzkr stop` | 자동 이동과 전투 제어 중지 |

### 사용 전 참고해 주세요

- 시각형은 전방, 청각형은 주변을 살핍니다. 마법 감지형은 이동만 할 때 우회 대상에서 뺍니다. 분류와 감지 범위는 추정값입니다. 여러 몹이 모여 있거나 목적지 바로 옆에 있는 경우에는 어그로가 생길 수 있습니다.
- 모집이 여러 개일 때 교전명과 버튼을 짝지을 수 없거나 확인창에서 교전 이름을 찾지 못하면 직접 신청하거나 입장해야 할 수 있습니다. RSR Auto는 교전 기믹을 피하지 않습니다.
- 돌발 58개와 긴급 교전 24개는 이벤트 ID로 구역을 구분합니다. 목록에 없는 이벤트는 건너뜁니다. NPC 대화와 물자 납품은 지원하지 않습니다.
- 외부 플러그인 및 자동 플레이 사용은 게임 운영정책에 따라 제재를 받을 수 있습니다.

### 문의

오류가 나면 [GitHub Issues](https://github.com/Beneficial-Pea/DalamudPlugins/issues)에 **BozjaKR**을 제목에 넣어 남겨 주세요. 맵과 구역, 돌발 또는 교전 이름, 문제가 생긴 시점, 상태창에 표시된 내용을 함께 적어 주시면 확인에 도움이 됩니다.

---

## English

[Installation](#installation) · [Getting started](#getting-started) · [Commands](#commands) · [Support](#support)

**BozjaKR 0.3.0** is an experimental Dalamud plugin for the Bozjan Southern Front and Zadnor. Choose a farming area and the plugin looks for nearby skirmishes. It can also register for Critical Engagements (CEs) in other areas and try to return you to your chosen camp afterward. BOCCHI is not required.

> [!IMPORTANT]
> Built against Korean Dalamud API 15. Travel, CE registration and entry, and the return trip have not been verified in game. Watch the recruitment window and your character on the first run.
>
> **Closing the window leaves automation running.** Use `/bzkr stop` to stop it.

### Changes in 0.3.0

- The current route stays active during detour planning. Late routes that turn you back or avoid a mob that has moved away are discarded.
- Long trips can use Mount Roulette. Disable **장거리 자동 탑승** to mount manually.
- New skirmishes default to at most 85% progress and at least 60 seconds remaining. Edit the limits and exclusion list under **돌발 선택 및 제외 목록**.
- A persistent stall triggers up to two recovery attempts. A failed skirmish is skipped for 60 seconds.

### Features

| Feature | How it works |
| --- | --- |
| **Skirmishes** | Skirmishes use RSR Henched. The plugin selects enemies from your current skirmish and keeps Henched active between targets. |
| **Critical Engagements** | The plugin attempts to register as soon as it detects recruitment and enter with 10 seconds remaining. It switches to RSR Auto on entry. Duels and raids are excluded. |
| **Return to camp** | After a CE outside your chosen area, the plugin tries to use Return and travel back via the aethernet once combat ends. |
| **Detours** | The avoidance radius defaults to 16 m. Set it to 0 to disable detours. Actual detection ranges vary. |

### Installation

1. Install [Rotation Solver Reborn](https://github.com/FFXIV-CombatReborn/RotationSolverReborn), [vnavmesh](https://github.com/awgil/ffxiv_navmesh) and [Lifestream](https://github.com/NightmareXIV/Lifestream).
2. Follow the [repository setup instructions](../../README.md#english). If you already use this repository for LogMimic, skip this step.
3. Disable any development copy, then search for **보즈야 전선 도우미 KR** in `/xlplugins`. Install it, open `/bzkr` and select **연동 점검** to check the integrations.

### Getting started

Turn off RSR, automatic RSR startup and other combat or movement automation. Area attacks can still hit unrelated enemies. On supported RSR builds, `/rotation Settings AoEType Off` disables area attacks, including in CEs.

Enter either zone and open `/bzkr`. **Selecting an unlocked aetheryte starts automation immediately.** Stopping the plugin does not cancel a submitted registration or a transfer already queued in Lifestream.

### Commands

| Command | Function |
| --- | --- |
| `/bzkr` | Toggle the settings window |
| `/bzkr stop` | Stop movement and combat automation |

### Before you play

Overlapping recruitment windows or unfamiliar prompts may require manual input. Area selection uses the IDs of 58 skirmishes and 24 CEs. Sight, sound and magic detection are estimated. NPC interactions, item turn-ins and mechanic avoidance are unsupported. Third-party tools and automation may result in account penalties.

### Support

Report issues on [GitHub Issues](https://github.com/Beneficial-Pea/DalamudPlugins/issues). Include BozjaKR in the title, the zone, area, event name, what happened and the status shown in the plugin window.

---

<details>
<summary>빌드 환경 · 테스트 기록 · 소스 및 라이선스 / Build, tests and license</summary>

한국용 pulip/Dalamud 15.0.4.2-19-g3e17d2743 (게임 버전 2026.11.25.0000.0000), .NET SDK 10.0.301 기준입니다. 한국 런처의 API와 FFXIVClientStructs 버전이 다르면 클라이언트가 종료될 수 있으므로 로드하지 마세요.

연동에 필요한 기능은 RSR의 `ChangeOperatingMode`와 `Henched`, vnavmesh의 `Nav.PathfindAvoid`, Lifestream의 `AethernetTeleportByPlaceNameId`입니다. 상태창의 RSR 표시는 플러그인이 보낸 요청을 기준으로 합니다. 돌발 인식이 끊기면 대상을 비웁니다. 돌발 목록에서 사라졌을 때는 최대 6.5초, 목록에는 남아 있지만 참가 ID가 끊겼을 때는 최대 15초 동안 Henched를 유지합니다. 완료가 확인되면 바로 해제합니다.

### 소스와 재빌드

.NET 10 SDK로 [src](src/)에서 아래 명령을 실행합니다. DalamudLibPath는 현재 클라이언트와 일치하는 Dalamud.dll 등이 있는 폴더입니다.

    dotnet build BozjaKR -c Release -p:DalamudLibPath="D:/Dalamud/dev"
    dotnet run --project Tests
    dotnet run --project Smoke -- "D:/Dalamud/dev" BozjaKR/bin/Release/net10.0/BozjaKR.dll

독립 실행 플러그인으로 BOCCHI 설치는 필요하지 않습니다. 원본 BOCCHI 8ba4865의 돌발 선별과 모드 중복 방지 방식을 참고해 2026-12-12에 새로 작성한 한국어 보즈야 전용 구현입니다. [AGPL-3.0](LICENSE)으로 제공합니다. DLL에 게임 및 외부 플러그인 라이브러리를 포함하지 않았습니다.

- https://github.com/OhKannaDuh/BOCCHI
- https://github.com/OhKannaDuh/Ocelot
- https://github.com/FFXIV-CombatReborn/RotationSolverReborn
- https://github.com/awgil/ffxiv_navmesh
- https://github.com/NightmareXIV/Lifestream (CustomAethernet 거점 좌표, IPC)
- https://github.com/aers/FFXIVClientStructs
- https://github.com/xivapi/ffxiv-datamining (DynamicEvent, MapMarker)
- [Botja f25c557](https://github.com/solenmingco/Botja/tree/f25c55721ffd2225a2cfb0d2a547c833ed6a5a1a/Botja/Services) · 구역별 활동 ID와 몹 감지 분류 참고. 이동 제어는 BozjaKR의 Travel.cs에서 처리합니다.

### 0.3.0 검증 범위

- [독립 로직 테스트 60개](verification/test03.txt) · [한국용 라이브러리 및 모의 서비스 검사](verification/smoke03.txt)
- 정상 이동 120초를 모의한 테스트에서는 경로를 한 번만 적용했습니다. 실제 캐릭터의 프레임별 움직임을 측정한 결과는 아닙니다.

- 한국용 배포본 출처 https://github.com/pulip/dalamud-distrib/tree/main/kr
- 사용한 배포 메타데이터는 verification/kr-version.json에 포함했습니다. 배포본 latest.7z의 MD5가 메타데이터와 일치했습니다. KR용 라이브러리는 재배포하지 않습니다.
- Tests는 돌발 ID, 모드 유지, 교전 신청·입장 시점, 이동 중 경로 대체, 구역 판정 등 독립 로직을 검사합니다. Smoke는 실제 BozjaKR.dll과 한국용 Dalamud 어셈블리를 로드한 뒤 모의 서비스로 생성자, 이벤트 등록·해제, IPC 유무, RSR 명령 순서를 검사합니다.
- Smoke에서 보이는 5, 1, 0은 각각 확인한 RSR 소스의 Henched, Auto, Off입니다. 비교한 소스 커밋은 RotationSolverReborn 3ed2d39, vnavmesh 38d2a24, Lifestream d478087입니다. 세 외부 플러그인과 실제로 통신하는 테스트는 아닙니다.
- 게임 프로세스가 필요한 모집창 클릭, 이동 결과, 데존, 에테라이트 전송, 논글쿨은 검증 대상에 포함되지 않았습니다. 테스트 결과는 [verification](verification/) 폴더에 있습니다.

</details>

[↑ 한국어](#한국어) · [↑ English](#english) · [플러그인 목록](../../README.md)
