<div align="center">

# BozjaKR · 보즈야 전선 도우미 KR

`Dalamud API 15`　`Experimental`　`/bzkr`

[플러그인 목록](../../README.md)　·　[한국어](#한국어)　·　[English](#english)

</div>

---

## 한국어

보즈야 남부전선과 자트노르 고원에서 돌발을 반복하거나, 원하는 교전과 연결된 IV군단 몬스터를 사냥할 때 쓰는 플러그인입니다.

[설치](#설치) · [자동 모드](#자동-모드) · [사냥 모드](#사냥-모드) · [명령어](#명령어) · [문의](#문의)

### 최신 변경 사항 · 0.7.0

이제 이동에는 **MappingTheRealm(MTR)**만 사용합니다. 이미 설치했다면 업데이트 후 그대로 사용하시면 됩니다. 이전 이동 플러그인의 호환 모드를 켜거나 별도 명령어를 입력할 필요는 없습니다.

돌발과 사냥 지점까지의 길은 MTR이 계산합니다. BozjaKR은 그 길에 주변 몬스터가 있는지 확인하고, 필요하면 우회할 구간을 다시 계산합니다. 짧게 우회할 때는 다음 길을 미리 찾아 두고 경유지에 도착할 때 이어서 이동합니다. 다른 플러그인이 MTR로 이동 중이면 끝날 때까지 기다립니다.

### 설치

먼저 [Rotation Solver Reborn(RSR)](https://github.com/FFXIV-CombatReborn/RotationSolverReborn), [MappingTheRealm](https://github.com/PunishXIV/MappingTheRealm), [Lifestream](https://github.com/NightmareXIV/Lifestream)을 설치해 주세요. 범위 공격을 자동으로 피하려면 [BossMod Reborn](https://github.com/FFXIV-CombatReborn/BossmodReborn)도 필요합니다.

1. `/xlsettings` → **실험적 기능**에 아래 두 저장소를 추가하고 체크한 뒤 저장합니다. 이미 등록한 주소는 건너뛰세요.

   `https://love.puni.sh/ment.json` (MappingTheRealm)

   `https://raw.githubusercontent.com/Beneficial-Pea/DalamudPlugins/main/pluginmaster.json`

2. `/xlplugins`에서 **MappingTheRealm**과 **보즈야 전선 도우미 KR**을 설치하고 활성화합니다. MTR을 처음 쓰는 경우 `/mtr`에서 초기 설정을 마쳐 주세요. 처음 방문한 지역은 지형 생성에 시간이 걸릴 수 있습니다.
3. `/bzkr config` → **플러그인 연동 → 연동 점검**에서 필요한 플러그인이 인식되는지 확인합니다.
4. RSR을 **Off**로 두고 자동 시작을 꺼 주세요. 다른 플러그인의 자동 전투나 이동 기능도 함께 끄면 조작이 겹치지 않습니다.

> 한국판 Dalamud용 시험 버전입니다.

### 자동 모드

기본 설정에서는 두 지역에 입장하면 메인 창이 열립니다. **자동 모드 → 활동 구역**에서 원하는 구역을 체크하고 **자동 모드 시작**을 눌러 주세요.

- **돌발 탐색**은 한 곳 이상 선택할 수 있습니다. 선택한 구역 중 한 곳에 있다면 현재 위치에서 출발합니다. 다음 돌발 미리 이동에도 같은 범위를 사용합니다. 남부전선과 자트노르의 선택은 따로 저장합니다.
- **복귀 거점**은 한 곳입니다. 거점 이름을 누르면 바로 이동합니다. 탐색 구역만 바꾸려면 위쪽 체크박스를 사용하세요. 복귀 거점이 있는 구역을 해제하면 남은 구역 중 번호가 가장 낮은 곳으로 복귀 거점이 바뀝니다.
- 처음 업데이트하면 기존에 저장한 거점의 구역만 체크되어 있습니다. 비상 교전 신청 범위와 사냥 모드의 대상은 기존 설정을 따릅니다.

**빠른 설정**에서는 다음 네 가지를 켜거나 끌 수 있습니다.

| 항목 | 동작 |
| --- | --- |
| 이동 시 탈것 자동 탑승 | 전투 중이 아닐 때 20m 이상 이동하면 탈것을 호출합니다. **설정 → 이동**에서 탈것을 지정할 수 있습니다. |
| 전과 2천만 달성 시 인증서 3장 교환 | 자트노르 고원의 시작 진지에서 의정관에게 전과 2천만을 사용하고 원래 구역으로 돌아옵니다. 계급 25와 교환 기능 해금이 필요합니다. |
| 다음 돌발 위치로 미리 이동 | 참여할 돌발이 없을 때 준비 중인 돌발이나 다음 연계 돌발의 예상 위치로 이동합니다. |
| 모든 구역의 비상 교전 자동 신청 및 입장 | 제외한 교전을 건너뛰고 모집이 시작되면 신청합니다. 다른 구역에서 교전을 마치면 데존을 거쳐 선택한 거점으로 돌아옵니다. |

#### 이동 중 같은 자리에 머무를 때

경로를 따라가는 중에 움직임이 없으면 **기록** 탭에서 복구 과정을 확인할 수 있습니다. 약 0.5초에 진행 상황을 확인하고 1초에 경로를 다시 요청합니다. 2초가 지나면 가까운 경유지를 찾고, 4초간 진전이 없으면 현재 경로를 중단합니다. 돌발로 이동 중이었다면 다른 방향으로 접근을 시도합니다. 전투, 시전, 로딩 중에는 이 시간을 세지 않습니다.

실행 중 통과한 구간과 막힌 위치는 잠시 기억합니다. 다시 지나갈 때는 지형과 몬스터 위치를 새로 확인하며, 실행을 중지하면 기록한 경로 정보는 지워집니다.

#### 돌발이 보이는데도 대기한다면

메인 창에서 제외 사유를 확인해 주세요. 기본값은 진행률 85% 이하, 남은 시간 60초 이상입니다. **이번 돌발로 이동**을 누르면 해당 돌발에 한해 진행률과 남은 시간 조건을 건너뜁니다. **현재 돌발 제외**를 눌렀다면 **설정 → 일반 돌발**에서 다시 선택할 수 있습니다.

일반 돌발에서는 RSR **Manual**로 해당 돌발의 적을 지정합니다. 주변 몬스터까지 공격 범위에 들어온다면 RSR의 범위 공격 설정을 확인해 주세요.

#### 비상 교전 입장 시점

- 일반 돌발에 참여하고 있지 않으면 입장이 가능해지는 대로 들어갑니다.
- 일반 돌발에 참여 중이면 비상 교전 시작 약 10초 전에 입장합니다. 돌발이 먼저 끝나면 바로 입장합니다.
- 입장 대기 중에는 필드에서 RSR **Auto**를 켜지 않습니다. 캐릭터의 교전 참가 정보와 전장 내 위치를 함께 확인하면 준비 시간에도 바로 켭니다.
- **설정 → 전투 → 비상 교전 입장 시 BossMod Reborn AI 켜기**는 기본으로 켜져 있습니다. 자동 회피 및 전투 이동을 사용하면 입장 시 `/bmrai on`을 보내고 요청이 접수되면 교전 종료나 중지 시 `/bmrai off`를 보냅니다. 기존 AI 사용 여부는 확인할 수 없으므로 직접 관리하는 분은 이 옵션을 꺼 주세요.
- 보스를 지정할 수 있는 교전은 대상이 나타나면 선택합니다. 여러 무리가 등장하는 일부 교전은 전투 시작 후 적개심 목록에서 전장 안의 적을 찾습니다.
- 예를 들어 복귀 거점을 3구역으로 정하고 2구역의 벨리아스를 마치면 **시작 지점으로 돌아가시겠습니까?**에 **예**를 누른 뒤 3구역 에테라이트로 이동합니다. 3구역 교전을 마치면 복귀하지 않습니다.

모집창이나 확인창에서 교전 이름과 버튼을 구분할 수 없으면 직접 신청하거나 입장해야 할 수 있습니다. 자동 회피는 BossMod Reborn이 인식하는 공격에 한해 작동합니다. 돌발의 NPC 대화와 물자 납품은 지원하지 않습니다.

### 사냥 모드

1. 자동 모드를 중지하고 메인 창에서 **사냥 모드**를 엽니다.
2. 구역과 사냥 대상을 선택합니다. 예를 들어 자트노르 고원에서 **3구역 → IV군단 헬다이버**를 고르면 연결된 교전을 확인할 수 있습니다.
3. 교전에도 참여하려면 **연계 돌발 및 비상 교전 자동 참가**를 켜 주세요. 끄면 지정한 몬스터만 사냥합니다.
4. **사냥 시작**을 누르면 해당 몬스터가 모여 있는 지점으로 이동합니다. 자동 모드에 저장한 거점은 그대로 유지됩니다.

사냥 모드에서는 이름이 같아도 돌발에 속한 몬스터는 제외합니다. 서버의 누적 처치 수를 알 수 없어 사냥 직후에 교전이 열리지 않을 수도 있습니다.

#### 한 번에 여러 마리 유인하기

| 설정 | 기본값 | 조절 방법 |
| --- | --- | --- |
| 탐색 반경 | 50m | 사냥 지점을 중심으로 대상을 찾는 범위입니다. |
| 목표 마릿수 | 5마리 | 한 마리씩 사냥하려면 1로 설정하세요. |
| 이동 제한 | 30m | 첫 대상이 이탈한다면 유인 중 이동할 거리를 줄여 주세요. |
| 유인 시간 | 15초 | 시간이 지나면 목표 마릿수에 도달하지 않아도 유인을 마칩니다. |
| 최소 HP | 80% | HP가 기준 아래로 떨어지면 추가 유인을 멈춥니다. |

첫 대상의 적개심을 확인한 뒤에는 다음 두 대상을 유인하는 데 필요한 이동 거리를 비교합니다. 미리 확인한 경로라도 이동 제한을 벗어나면 사용하지 않습니다. **유인 후 자동 집결**을 켜면 뒤처진 몬스터와의 거리도 고려해 집결 지점을 고릅니다. **유인 설정 초기화**를 누르면 기본값으로 돌아갑니다.

#### 사냥 지점 저장하기

사냥을 중지한 뒤 **설정 → 사냥 모드**에서 대상을 고르고 **현재 위치를 사냥 지점으로 추가**를 눌러 주세요. **지점별 목표**를 0으로 두면 공통 목표 마릿수를 따릅니다.

- 저장한 지점이 없으면 기본 경로를 순환합니다.
- 한 곳만 저장하면 그곳에서 몬스터가 다시 나타나기를 기다립니다.
- 여러 곳을 저장하면 사냥 가능한 대상이 많은 곳을 우선합니다. 다른 사람이 상대하는 몬스터만 2.5초 동안 보이거나 6초 동안 대상이 없으면 다음 지점으로 이동합니다.

### 명령어

| 명령어 | 기능 |
| --- | --- |
| `/bzkr` | 메인 창 열기 또는 닫기 |
| `/bzkr config` | 설정 창 열기 |
| `/bzkr stop` | 자동 이동 및 전투 제어 중지 |

**창을 닫아도 실행은 계속됩니다.** 종료하려면 실행 중인 모드의 중지 버튼을 누르거나 `/bzkr stop`을 입력해 주세요. 이미 접수된 교전 신청이나 Lifestream 이동 요청은 취소되지 않습니다.

### 문의

문제가 생기면 메인 창의 **기록** 탭에서 최근 행동 60건을 확인할 수 있습니다. [GitHub Issues](https://github.com/Beneficial-Pea/DalamudPlugins/issues)에 **BozjaKR**로 시작하는 제목으로 글을 올려 주세요. 본문에 지역과 구역, 교전 이름, 문제가 발생한 시점과 당시 상태 문구를 남겨 주세요.

---

## English

BozjaKR supports skirmishes, Critical Engagements and targeted hunting in the Southern Bozjan Front and Zadnor on the Korean client.

**Latest update · 0.7.0** requires MappingTheRealm (MTR) for all ground movement. BozjaKR checks routes for nearby enemies, prepares the next leg while moving, and waits if another plugin is using MTR. No compatibility bridge is needed.

### Setup

1. Install Rotation Solver Reborn (RSR), MappingTheRealm (from `https://love.puni.sh/ment.json`) and Lifestream. Complete initial setup with `/mtr` and let it build the current map. BossMod Reborn is optional for area attack avoidance. Set RSR to Off and disable auto-start and competing movement or combat controls.
2. Add `https://raw.githubusercontent.com/Beneficial-Pea/DalamudPlugins/main/pluginmaster.json` under the experimental settings in `/xlsettings`. Enable the repository and save.
3. Install **보즈야 전선 도우미 KR** through `/xlplugins`. Use `/bzkr config` → **플러그인 연동 → 연동 점검** to check dependencies.

### Using the plugin

- **Auto mode (자동 모드)** searches all checked sectors for skirmishes and upcoming events. Each map saves its own selection. Starting in a checked sector keeps you there. Click a camp to travel there immediately and set it as your return point. The optional proof exchange spends 20 million mettle for three proofs in Zadnor.
- **Critical Engagements** are joined as soon as entry opens unless a skirmish is in progress. In that case the plugin waits until the skirmish ends or about 10 seconds remain before the engagement begins, whichever comes first. RSR Auto starts once the local event slot and arena position match, including during warmup. BossMod Reborn AI control sends `/bmrai on` on arrival and `/bmrai off` on exit. Disable **비상 교전 입장 시 BossMod Reborn AI 켜기** under **전투** if you manage AI yourself.
- **Hunting mode (사냥 모드)** runs separately. Stop Auto mode, select a sector and target, then press **사냥 시작**. The default pull target is five enemies. Set **목표 마릿수** to one for single targets.
- **`/bzkr`** toggles the main window. Use **`/bzkr stop`** to stop automation. Closing the window leaves it running. Submitted applications and travel requests may still complete.

This experimental build has not been tested in a live game session. Third-party plugins and automation may result in account penalties. Please report problems on [GitHub Issues](https://github.com/Beneficial-Pea/DalamudPlugins/issues) with the event, sector and status shown in **기록**.

---

<details>
<summary>빌드 환경 · 검증 결과 · 소스 및 라이선스 / Build, tests and license</summary>

한국용 pulip/Dalamud 15.0.4.2-23-g0ff7d32ee (게임 버전 2026.11.25.0000.0000), .NET SDK 10.0.301 기준입니다. 한국 런처의 API와 FFXIVClientStructs 버전이 다르면 클라이언트가 종료될 수 있으므로 로드하지 마세요.

연동에 필요한 기능은 RSR의 `ChangeOperatingMode`와 `Manual`, MappingTheRealm의 `CalculatePath`와 `MoveAlongPath` 등 직접 이동 API, Lifestream의 `AethernetTeleportByPlaceNameId`입니다. 상태창의 RSR 표시는 플러그인이 보낸 요청을 기준으로 합니다. 돌발 인식이 끊기면 대상을 비웁니다. 돌발 목록에서 사라졌을 때는 최대 6.5초, 목록에는 남아 있지만 참가 ID가 끊겼을 때는 최대 15초 동안 설정한 모드를 유지합니다. 완료가 확인되면 바로 해제합니다.

### 소스와 재빌드

.NET 10 SDK로 [src](src/)에서 아래 명령을 실행합니다. DalamudLibPath는 현재 클라이언트와 일치하는 Dalamud.dll 등이 있는 폴더입니다.

    dotnet build BozjaKR -c Release -p:DalamudLibPath="D:/Dalamud/dev"
    dotnet run --project Tests
    dotnet run --project Smoke -- "D:/Dalamud/dev" BozjaKR/bin/Release/net10.0/BozjaKR.dll

BozjaKR은 [AGPL-3.0](LICENSE)으로 배포합니다. [개발 참고 자료 및 라이선스](NOTICE.md)에서 출처를 확인할 수 있습니다. 게임과 외부 플러그인의 라이브러리는 배포 파일에 포함하지 않습니다.

- [Ocelot cd9742f](https://github.com/OhKannaDuh/Ocelot/tree/cd9742fc15a162fd9b9f5fc5579d0030c90ced4c) · UI 테마와 위젯을 수정해 사용했습니다. [MIT 라이선스](Ocelot-LICENSE.txt)
- [BossMod Reborn 30dea8f](https://github.com/FFXIV-CombatReborn/BossmodReborn/tree/30dea8fa2589a7c1a0fcc6ee1a3a640ac5d9959f) · 이동 프리셋, 위험 위치 IPC, AI 명령 및 비상 교전 보스 ID
- https://github.com/FFXIV-CombatReborn/RotationSolverReborn
- [MappingTheRealm 48408f1](https://github.com/PunishXIV/MappingTheRealm/blob/48408f178597cb46dac1e5be26eaf7f995e1887bbccff1f3758ff9920de17964/IPC/MappingTheRealmIpc.cs) · 경로 계산, 지형 조회, 이동 및 취소
- https://github.com/NightmareXIV/Lifestream (CustomAethernet 거점 좌표, IPC)
- https://github.com/aers/FFXIVClientStructs
- https://github.com/xivapi/ffxiv-datamining (DynamicEvent, MapMarker)
- [Botja f25c557](https://github.com/solenmingco/Botja/tree/f25c55721ffd2225a2cfb0d2a547c833ed6a5a1a/Botja/Services) · 구역별 활동 ID와 몬스터 감지 분류 참고. 이동 제어는 BozjaKR의 Travel.cs에서 처리합니다.

남부전선의 순환 순서는 [BozjaBuddy의 A·B·C·D 동선](https://github.com/kaleidocli/BozjaBuddy/blob/979dd4a5fac436e1045791b1d45d9518e9d1d6fc/BozjaBuddy/db/img/farm_cluster_1.png)을 참고했습니다. 두 지역의 밀집지 34곳은 [xivfo 지도](https://github.com/ClassicRagu/xivfo/tree/ff154e5f73f08816f83ae7b80c9399e161d5efc0/src/static/bozja/Farming/Fragment_Map)의 IV군단 위치 330개를 묶어 추정했습니다. 지도만으로는 어떤 종류가 있는지 알 수 없어 현장에서 지형과 사냥 대상을 다시 확인합니다.

### 검증 결과

[로직 테스트 549개](verification/test0700.txt)와 [한국판 Dalamud 모의 점검 73개](verification/smoke0700.txt)를 통과했습니다. [한국판 빌드 정보](verification/kr-version.json)와 [배포 파일 체크섬](verification/SHA256SUMS)을 확인할 수 있습니다. 실제 게임에서의 창 배치, 이동과 전투 동작은 확인하지 못했습니다.

</details>
