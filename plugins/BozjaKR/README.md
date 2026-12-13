<div align="center">

# BozjaKR · 보즈야 전선 도우미 KR

`Dalamud API 15`　`Experimental`　`/bzkr`

[플러그인 목록](../../README.md)　·　[한국어](#한국어)　·　[English](#english)

</div>

---

## 한국어

[설치](#설치) · [사용 방법](#사용-방법) · [명령어](#명령어) · [문의](#문의)

**BozjaKR**입니다.

보즈야 남부전선이나 자트노르 고원에서 원하는 구역을 선택하면 그 안에서 가까운 돌발을 찾아 이동합니다. 다른 구역의 긴급 교전에 참가한 뒤에는 처음 선택한 거점으로 돌아갑니다.

- **시작**을 눌렀을 때 선택한 구역에 있다면 그 자리에서 돌발을 찾습니다. 남부전선과 자트노르 1·2·3구역 모두 적용됩니다. 에테라이트로 이동하고 싶을 때는 거점 이름을 직접 눌러 주세요.
- **이동 시 자동 탑승**을 켜 두면 20m 이상 이동할 때 지정한 탈것을 호출합니다. 처음에 탑승하지 못하면 최대 두 번 더 시도합니다. 교전 중에는 타지 않습니다.
- **Manual**은 참가 확인과 하차가 끝나면 첫 몹이 나타나기 전에도 켜집니다. 첫 대상과 다음 대상을 더 자주 확인하고, 같은 모드로 반복 전환하지 않습니다.


### 긴급 교전 신청과 입장

게임에서는 이미 신청이 끝났는데 메인 창에 ‘버튼 확인 필요’가 나타났다 사라지던 문제를 고쳤습니다. 0.4.13부터는 해당 교전의 **참가 취소** 버튼이 보이면 **신청 완료**로 표시합니다. 취소 버튼은 누르지 않습니다. 신청을 확인한 뒤에는 같은 모집에서 신청 버튼을 다시 찾지 않습니다.

**일반 돌발에 참여 중이 아니면 입장 버튼이 활성화되는 대로 바로 누릅니다.** 돌발로 이동하거나 다음 돌발을 기다리는 중에도 마찬가지입니다.

일반 돌발에 참여 중이면 비상 교전 전투 시작 10초 전부터 입장을 시도합니다. 그 전에 돌발이 끝나면 곧바로 입장을 시도합니다. 모집 마감 시간과 전투 시작 시간은 따로 확인합니다. 입장 요청 후 3초가 지나도 전장에 도착하지 않았고 여전히 입장할 수 있다면 다시 시도합니다.

입장을 요청한 뒤에는 RSR을 Off로 둡니다. 전장 안에 도착한 뒤에도 준비 중에는 기다립니다. 전투가 시작되고 내 교전 ID와 전장 안 위치가 확인돼야 Auto로 전환합니다. 위치 정보가 없으면 필드몹을 공격하지 않도록 Auto를 켜지 않습니다.

### 입장하면 메인 창이 열립니다

남부전선이나 자트노르 고원에 들어가면 로딩과 컷신이 끝난 뒤 **메인 창의 자동 모드 탭**이 한 번 열립니다. 시작 버튼과 활동 구역, 빠른 설정을 바로 볼 수 있습니다. ‘간략히’를 쓰던 분도 입장할 때는 구역 목록이 펼쳐지고, 창을 닫으면 기존 표시 방식으로 돌아갑니다.

창이 열려도 자동으로 사냥을 시작하지 않습니다. 시작 버튼을 누르거나 거점을 선택해 주세요. 창을 닫은 뒤 같은 지역에서 에테라이트를 이용해도 다시 열리지 않습니다.

톱니바퀴 또는 `/bzkr config`로 설정창을 열고 **화면 → 보즈야·자트노르 입장 시 메인 창 자동 열기**에서 바꿀 수 있습니다. 이전 버전에서 자동 열기를 꺼 두셨다면 이 옵션을 켜 주세요.

### 전과 인증서 자동 교환

자트노르 고원에서 전과가 2천만 이상 쌓이면 시작 진지의 의정관에게 가서 **전과 20,000,000을 인증서 3장으로 교환**하고 원래 선택한 구역으로 돌아옵니다. 계급 25를 달성하고 의정관에게 교환 기능을 먼저 해금해 주세요.

메인 창 **빠른 설정 → 전과 2천만 달성 시 인증서 3장 교환**을 켜면 자동 모드 실행 중에 작동합니다. 기본은 꺼짐입니다. 켜 둔 상태에서는 전과가 다시 2천만 이상 쌓일 때마다 교환합니다.

- 진행 중인 교전이 끝날 때까지 기다립니다. 남부전선에서는 교환할 수 있다는 안내만 표시하며 자동 퇴장하지 않습니다.
- 전과 인증서를 사용해 훈장을 받는 선택지는 누르지 않습니다. 확인창의 금액과 수량을 식별하지 못하거나 교환 결과가 확인되지 않으면 자동화를 중지합니다. 이때 다시 시작하기 전에 남은 전과를 확인해 주세요.
- 교환을 확정한 뒤에는 플러그인을 중지해도 이미 보낸 요청이 취소되지 않습니다.


### 몹팜 사용법

몹을 여럿 당겼는데 제각각 떨어져 있어서 광역기가 한두 마리만 맞는 경우가 있었습니다. 0.5.0부터는 **몰이 후 자동 집결**이 기본으로 켜집니다. 몹들이 흩어져 있으면 첫 몹의 이동 제한 안에서 짧게 한 번 움직여 모으고, 이미 가까이 붙었으면 바로 싸웁니다. HP가 낮거나 다른 몹이 따라붙었을 때는 집결을 건너뜁니다. 보모리에서 위험 위치 정보를 받을 수 있으면 집결 경로도 확인합니다.


0.4.16부터 **탐색 반경**과 **이동 제한**을 따로 조절할 수 있습니다. 기본 설정에서는 사냥 지점 주변 50m까지 살펴보고, 첫 몹이 붙은 뒤에는 30m 안에서 다음 몹을 당길 자리를 찾습니다. 탱커라면 멀리 있는 몹도 원거리 공격이 닿는 곳까지만 다가갑니다.

이전 버전의 몰이 기본값을 그대로 쓰셨다면 업데이트할 때 새 기본값이 적용됩니다. 직접 바꾼 몰이 설정은 유지됩니다. 새 값으로 맞추려면 몹팜을 멈추고 **몹팜 탭 → 몹팜 설정 → 몰이 기본값 적용**을 눌러 주세요. 사냥 지점, 선택한 몹, 연계 교전 설정은 그대로 남습니다.

| 설정 | 기본값 | 동작 |
| --- | --- | --- |
| 탐색 반경 | 50m | 저장한 지점이나 현재 밀집지를 중심으로 새 대상을 찾습니다. 10~100m까지 조절할 수 있습니다. |
| 목표 마릿수 | 5마리 | 1~20마리 중 선택합니다. 1마리로 두면 한 마리씩 잡습니다. |
| 이동 제한 | 30m | 첫 몹의 시작 위치와 현재 위치를 기준으로 이동 경로를 제한합니다. 8~30m까지 조절할 수 있습니다. |
| 몰이 시간 | 15초 | 첫 몹이 붙은 뒤부터 계산합니다. 5~60초까지 조절할 수 있습니다. |
| 최소 HP | 80% | 이보다 낮으면 추가 몰이를 멈춥니다. 0~100%까지 조절할 수 있습니다. |
| 몰이 후 자동 집결 | 켜짐 | 집결 위치를 한 번 정하고 최대 2.2초 동안 이동을 시도합니다. |
| 탱커 원거리 풀 | 켜짐 | 사거리와 사용 가능 여부를 확인해 탱커의 원거리 공격으로 끌어옵니다. |

**몹은 모이는데 한 마리씩만 때린다면** RSR에서 광역기 설정(AoEType)이 Full인지 확인해 주세요. 몹팜은 Manual을 유지하며 RSR의 광역기 설정을 변경하지 않습니다. 광역기는 주변의 다른 몹도 맞힐 수 있습니다.

첫 몹이 돌아간다면 이동 제한을 조금씩 줄여 보세요. 서버의 실제 추적 한계는 알 수 없어 첫 몹을 처음 확인한 위치를 기준으로 거리를 추정합니다. 마릿수는 목표치이며 다른 몹이 함께 따라붙을 수도 있습니다.

#### 사냥 시작하기

1. 자동 모드가 실행 중이면 먼저 중지해 주세요. 두 모드는 동시에 실행되지 않습니다.
2. 메인 창의 **몹팜** 탭에서 구역과 몹을 고릅니다. 예를 들어 자트노르 고원에서 **3구역 → IV군단 헬다이버**를 선택하면 아래에 연계 교전이 표시됩니다.
3. **몹팜 시작**을 누르면 선택한 구역의 밀집지로 이동합니다. 이미 그 구역에 있다면 현재 위치에서 출발합니다. 자동 모드에 저장해 둔 거점은 그대로 남습니다.
4. 교전까지 이어서 하려면 시작 전에 **선택한 연계 돌발·긴급 교전 참가**를 켜 주세요. 제외해 둔 교전은 계속 제외됩니다. 연계 교전이 사라지면 후속 교전을 90초간 기다립니다. 옵션을 끄면 선택한 몹만 사냥합니다.

#### 자주 가는 사냥터 저장하기

몹팜을 멈추고 **설정 → 소환 몹 사냥**에서 몹을 고른 다음, 원하는 자리에서 **현재 위치를 사냥 지점으로 추가**를 눌러 주세요. **지점 목표**를 0으로 두면 공통 마릿수를 따릅니다. 가령 좁은 곳은 3마리, 넓은 곳은 6마리로 따로 지정할 수 있습니다.

- 한 곳만 저장하면 그 자리에서 재등장을 기다립니다. 예전에 저장한 지점도 그대로 쓸 수 있습니다.
- 두 곳 이상 저장하면 화면에 잡힌 대상 중 다른 사람이 잡고 있지 않은 몹이 많은 곳을 우선합니다. 사냥할 대상이 없고 다른 사람이 잡고 있는 몹만 2.5초간 보이거나, 6초간 비어 있으면 다른 지점으로 이동합니다. 방금 떠난 곳은 25초 동안 우선순위를 낮춥니다.
- **지점 해제**로 저장한 곳을 모두 지우면 기본 밀집지 순환으로 돌아갑니다.

밀집지에 도착해서 6초 동안 대상이 보이지 않으면 다음 지점으로 이동합니다. 몹팜은 RSR Manual을 사용하며, 선택한 몹과 이름이 같아도 돌발에 속한 몹은 대상으로 잡지 않습니다. 서버의 누적 처치 수와 재등장 시각은 확인할 수 없어 교전이 바로 열리지 않을 수 있습니다.

남부전선의 순환 순서는 [BozjaBuddy의 A·B·C·D 동선](https://github.com/kaleidocli/BozjaBuddy/blob/979dd4a5fac436e1045791b1d45d9518e9d1d6fc/BozjaBuddy/db/img/farm_cluster_1.png)을 참고했습니다. 두 지역의 밀집지 34곳은 [xivfo 지도](https://github.com/ClassicRagu/xivfo/tree/ff154e5f73f08816f83ae7b80c9399e161d5efc0/src/static/bozja/Farming/Fragment_Map)의 IV군단 위치 330개를 묶어 추정했습니다. 지도만으로는 어떤 종류가 있는지 알 수 없어 현장에서 지형과 대상 몹을 다시 확인합니다.


> [!IMPORTANT]
> 한국용 Dalamud API 15로 빌드한 **시험판**입니다. 실제 게임에서 이동 경로, 긴급 교전 신청·입장, 데존 후 복귀까지는 아직 확인하지 못했습니다. 처음에는 모집창과 캐릭터의 움직임을 함께 확인해 주세요.
>
> **창을 닫아도 계속 작동합니다.** 멈추려면 `/bzkr stop`을 입력하세요.


### 이동과 참여 조건

0.5.0에서는 같은 자리에서 앞뒤로 움직이거나 빙 돌면서 목적지에 가까워지지 않으면 다른 방향으로 진입을 시도합니다. 탑승 대기 중에 미리 찾은 길은 출발 전에 위치와 몹을 다시 확인한 뒤 사용합니다.

돌발이 여러 개 떠 있을 때는 최대 세 곳의 실제 이동 경로를 비교합니다. 경로 응답이 늦으면 거리 추정치를 사용합니다. 최근 진행 속도, 도착 전에 끝날 가능성, 주변에 보이는 인원, 연계 여부와 길목의 몹도 고려합니다. 이미 참여한 돌발은 계속 진행합니다.

**왜 멈췄는지 궁금할 때는** 메인 창의 **기록** 탭을 열어 주세요. 돌발 선택과 종료, 우회, 사냥 지점 변경, 비상 교전 신청과 입장 상태 등 최근 60건을 시간과 함께 표시합니다. 기록은 메모리에만 남고 **기록 지우기**로 비울 수 있습니다.


몹 앞에서 우회 경로를 찾느라 오래 멈춰 서던 부분을 손봤습니다. 한 번의 우회 탐색은 반대쪽 길 확인과 재시도를 합쳐 **최대 1초**로 잡았습니다. 안전한 길이 있으면 지름길은 0.2초까지만 더 살펴봅니다. 길을 찾지 못했을 때는 몹 사이로 직진하지 않고 다른 진입 지점을 확인합니다. 게임 프레임이 멈추거나 지형을 불러오는 동안에는 실제 대기 시간이 더 길어질 수 있습니다.

0.4.15에서 자트노르 3구역을 돌다가 다음 돌발이 떠 있는데도 **돌발 대기**로 돌아가던 문제를 손봤습니다. ‘화려한 첫선’에서 ‘술사대대의 반격’으로 갈 때와 ‘술사대대의 반격’에서 ‘사제의 연’으로 갈 때 모두 확인했습니다. 이전 돌발이 끝나면 그때 실제로 떠 있는 돌발 중 참여 조건에 맞는 곳을 바로 찾습니다.

진행률이나 남은 시간 때문에 출발하지 않을 때는 돌발 이름 옆에 이유가 표시됩니다. 그래도 참여하고 싶다면 **이번 돌발로 이동**을 눌러 주세요. 이번 한 번만 해당 조건을 건너뛰며, 직접 제외한 돌발에는 적용되지 않습니다.


- 새 경로를 찾는 동안에는 기존 경로를 따라가되, 감지 범위에 들어가기 직전까지 길을 찾지 못하면 잠시 멈춥니다. 새 우회 경로가 늦게 도착해서 되돌아가야 하거나, 피하려던 몹이 이미 지나갔다면 새 경로를 버립니다.
- 20m 이상 이동할 때는 탈것을 호출하고 돌발 근처에서 내립니다. 직접 타고 싶다면 **이동 시 자동 탑승**을 꺼 주세요.
- **설정 → 자동 모드**에서 신규 돌발의 최대 진행률과 최소 남은 시간을 바꿀 수 있습니다. 기본값은 85%와 60초입니다. 이미 참가한 돌발은 끝까지 진행합니다.
- 돌발로 가는 길이 막히면 주변 몹을 피해 짧게 우회할 지점을 최대 두 번 찾습니다. 끝내 접근하지 못하면 돌발 이름과 남은 대기 시간을 표시하고 3초 뒤 다시 후보에 넣습니다. 계속 빼고 싶은 돌발은 **현재 돌발 제외**를 눌러 주세요.

### 주요 기능

| 기능 | 동작 |
| --- | --- |
| **일반 돌발** | 현재 참여 중인 돌발에 속한 적만 대상으로 고릅니다. 선택한 RSR 모드를 유지해 몹이 바뀔 때마다 껐다 켜지 않도록 했습니다. |
| **긴급 교전** | 모집 즉시 신청합니다. 일반 돌발 중이면 전투 시작 10초 전부터, 그 외에는 입장이 열리면 바로 시도합니다. 전장 안에서 교전이 시작되면 RSR Auto로 전환합니다. 일기토와 공략전은 제외했습니다. |
| **구역 복귀** | 다른 구역에서 긴급 교전을 마쳤을 때 작동합니다. 전투가 풀리면 데존을 쓰고 처음 지정한 에테라이트로 이동을 시도합니다. |
| **일반 몹 우회** | 이동 경로에 있는 적을 돌아가는 기능입니다. 기본 반경은 16m입니다. 너무 멀리 돌아가면 값을 줄여 보세요. 0으로 설정하면 꺼집니다. |

### 설치

먼저 [Rotation Solver Reborn(RSR)](https://github.com/FFXIV-CombatReborn/RotationSolverReborn), [vnavmesh](https://github.com/awgil/ffxiv_navmesh), [Lifestream](https://github.com/NightmareXIV/Lifestream)을 설치해 주세요.

1. `/xlsettings` → **실험적 기능**에서 아래 저장소를 추가하고 체크한 뒤 저장합니다. 로그미믹을 같은 주소로 설치했다면 바로 2번으로 넘어가세요.

   ```text
   https://raw.githubusercontent.com/Beneficial-Pea/DalamudPlugins/main/pluginmaster.json
   ```

2. `/xlplugins`에서 **보즈야 전선 도우미 KR**을 검색해 설치합니다.
3. `/bzkr config`를 열고 **플러그인 연동 → 연동 점검**을 누릅니다. 누락된 항목이 나오면 해당 플러그인의 설치 상태와 버전을 확인해 주세요.

### 사용 방법

1. RSR을 Off로 두고, RSR 자동 시작과 다른 자동 전투·이동 기능을 꺼 주세요. **주변 일반 몹까지 맞는다면** RSR의 광역기 설정도 확인하세요. 지원 버전에서는 `/rotation Settings AoEType Off`로 끌 수 있습니다. 이 설정은 긴급 교전에도 적용됩니다.
2. 보즈야 남부전선이나 자트노르 고원에 들어가 `/bzkr`을 엽니다.
3. **자동 모드 시작**을 누르거나, 바로 이동하려면 해금한 에테라이트를 선택하세요. 보즈야 2구역은 동쪽과 서쪽 중 원하는 거점을 고를 수 있습니다.
4. 종료할 때는 창에서 **중지**를 누르거나 `/bzkr stop`을 입력합니다. 이미 접수된 교전 신청이나 Lifestream 전송은 취소되지 않습니다.

### 명령어

| 명령어 | 기능 |
| --- | --- |
| `/bzkr` | 메인 창 열기·닫기 |
| `/bzkr config` | 설정 창 열기 |
| `/bzkr stop` | 자동 이동과 전투 제어 중지 |

### 사용 전 참고해 주세요

- 모집이 여러 개일 때 교전명과 버튼을 짝지을 수 없거나 확인창에서 교전 이름을 찾지 못하면 직접 신청하거나 입장해야 할 수 있습니다. 긴급 교전 회피는 보스모드 리본이 인식하는 장판에 한정됩니다.
- 돌발 58개와 긴급 교전 24개는 이벤트 ID로 구역을 구분합니다. 목록에 없는 이벤트는 건너뜁니다. NPC 대화와 물자 납품은 지원하지 않습니다.
- 외부 플러그인 및 자동 플레이 사용은 게임 운영정책에 따라 제재를 받을 수 있습니다.

### 문의

오류가 나면 [GitHub Issues](https://github.com/Beneficial-Pea/DalamudPlugins/issues)에 **BozjaKR**을 제목에 넣어 남겨 주세요. 맵과 구역, 돌발 또는 교전 이름, 문제가 생긴 시점, 상태창에 표시된 내용을 함께 적어 주시면 확인에 도움이 됩니다.

---

## English

[Installation](#installation) · [Getting started](#getting-started) · [Commands](#commands) · [Support](#support)

**BozjaKR 0.5.0** is an experimental Dalamud plugin for the Bozjan Southern Front and Zadnor. Choose a farming area and the plugin looks for nearby skirmishes. It can also register for Critical Engagements (CEs) in other areas and try to return you to your chosen camp afterward.

### Changes in 0.5.0

The plugin detects repeated reversals without progress, previews routes during mounting and compares up to three ground paths when selecting a skirmish. It also considers observed progress, nearby players, obstacles and linked events. The **기록** tab shows the last 60 actions in memory.

Mob farming can now group scattered enemies with one short movement after pulling. Turn off **몰이 후 자동 집결** to disable it. Save multiple locations for the same target with **현재 위치를 사냥 지점으로 추가** and set **지점 목표** for each location. Zero uses the global target count. A single saved location remains fixed. Multiple locations rotate when empty or occupied.

### Changes in 0.4.17

The plugin tries to enter a Critical Engagement as soon as admission opens unless you are in a live skirmish. In that case, it tries when the skirmish ends or the CE countdown reaches ten seconds, whichever comes first. Detour planning shares a one-second budget across turns, both sides and retries. If navigation times out, the plugin only uses a verified route. Loading and frame stalls can delay movement.

### Changes in 0.4.16

Mob farming now searches within 50 m of the saved spot or current pack by default. After the first pull, movement is limited to 30 m from both the first enemy’s original and current positions. The default goal is five enemies within 15 seconds. Additional pulls stop below 80% HP. Custom pull settings are preserved. Stop farming and press **몰이 기본값 적용** to apply the new defaults without changing saved locations or linked events.

### Changes in 0.4.15

When a skirmish ends, the plugin checks for eligible live skirmishes in the same update. If the route fails, it tries short detours and makes the event eligible again after three seconds. The main window shows why an event was skipped. **이번 돌발로 이동** overrides progress and time limits for one event only.

### Changes in 0.4.14

Mob farming now checks the distance to a reachable attack position. Tanks can tag enemies beyond the movement radius while staying inside it. The plugin dismounts when the first enemy engages, checks personal enmity during target updates and tries another candidate if the route fails. The CE fixes from 0.4.13 are included.

### Changes in 0.4.13

The Korean withdrawal button confirms registration for the matching CE. The plugin stops scanning for signup once confirmed. See 0.4.17 for current entry timing. RSR stays Off during CE warmup and switches to Auto only after battle starts and the local event ID and arena position match. If the arena marker is missing, Auto remains off.

### Changes in 0.4.12

Mob farming now gathers up to four selected enemies by default. Adjust the group size, radius (22 m), gathering time (12 seconds), HP threshold (65%) and tank ranged pulls before starting. Set the count to one to disable extra pulls. The plugin checks both the first enemy’s original and current positions, including navigation turns. The actual reset distance is unknown. RSR stays in Manual and controls AoE use. Check AoEType in RSR if it only attacks one enemy.

### Changes in 0.4.11

Automatic mode and mob farming now have separate start and stop buttons. Stop the current mode before switching. When travelling between skirmishes, each detour gets a shared 2.4-second budget across turns. If the first query stalls for 0.9 seconds, the plugin checks alternate waypoints. A verified route can be used after at most 0.7 seconds of looking for shortcuts. Failed approaches can retry, so total travel time varies.

### Changes in 0.4.10

Skirmish entry now checks the approach, the dismount point and the route to the first enemy. The plugin estimates short patrol movements and turns, checks for magic-sensitive enemies near combat and looks for a safe flank when the center is blocked. If BossMod Reborn reports hazards, the plugin checks the upcoming route at roughly one-meter intervals, including corners. Your existing avoidance radius is preserved.

### Changes in 0.4.9

Start in place when you are already in the selected sector. Click the camp itself to travel there. Auto-mount now applies to trips of 20 m or more.

Manual starts on confirmed entry after dismounting. The plugin checks for new targets more frequently and stays for subsequent waves. In Zadnor, it prioritizes Koja while tethered to Yamatsumi. Tanks can reserve Interject and Low Blow for interruptible casts by the rock familiar in When Mages Rage. The temporary RSR target filters depend on your RSR version. Check the combat settings for compatibility.

### Changes in 0.4.8

After loading and cutscenes, the main window opens once on the **자동 모드** tab with camp selection and quick settings visible. Farming stays idle until you start it. The compact preference is restored when you close the window. Aethernet transfers within the same area do not reopen it.

Use the cog or `/bzkr config` to open settings. Under **화면**, the **보즈야·자트노르 입장 시 메인 창 자동 열기** option retains your previous auto-open preference.

### Changes in 0.4.7

Enable **전과 2천만 달성 시 인증서 3장 교환** in quick settings to spend 20,000,000 mettle for three Proofs of Mettle whenever the threshold is reached during automation. This is off by default. Unlock Resistance honors at rank 25 first.

In Zadnor, the plugin waits for combat to end, visits the Resistance councilor at the starting camp and returns to your selected camp after verifying the deduction. It leaves your proofs unspent. On the Southern Front it only shows a reminder. Check your balance before restarting if a transaction times out. Stopping cannot undo a submitted exchange.

### Changes in 0.4.6

Selecting an area at the entrance now directs the player to the local crystal and requests an aethernet transfer through Lifestream. The plugin checks the destination coordinates before waiting for activities. You can select the active area again to travel back. Unlock the destination first.

### Changes in 0.4.4

Detours now check several nearby enemies, try gaps or a short pass behind sight-based enemies, and validate each leg on the ground mesh before issuing one movement command. The existing route can pause if a mob gets too close during planning.

### Mob farming

Open **몹팜**, select the sector and enemy, then press **몹팜 시작**. A saved spot takes priority and uses the configured search radius. Clear it with **지점 해제** in **설정 → 소환 몹 사냥** to resume patrols. The plugin checks the terrain and live enemy IDs at estimated pack locations, moving on after six seconds without a match.

By default this mode hunts the selected field enemy using RSR Manual. Enable **선택한 연계 돌발·긴급 교전 참가** to join linked skirmishes and CEs, respecting exclusions. The plugin waits 90 seconds for follow-ups. Instance kill counts and spawn timers are unknown.

### Changes in 0.4.3

Drag the gold grip at the bottom right to resize the main and settings windows. Both regular and compact modes remember their own size during the session. The controls stay at the top, and content scrolls inside the gold frame. Unpin the window in Dalamud if resizing is locked.

### Changes in 0.4.2

- **다음 돌발 미리 이동** is enabled by default. While idle, travel to an enabled preparation in the chosen sector or a predicted follow-up from one of 14 known pairs. The main window distinguishes live preparation from an estimate. No ACT installation is needed. Predictions cannot cover every spawn.
- When a skirmish starts, ride past the perimeter, then try up to two alternate entry points if needed. Combat approaches account for nearby idle enemies.
- Under **이동**, select one unlocked mount or use Mount Roulette. If the chosen mount is unavailable, the plugin travels on foot.
- BossMod Reborn evasion stays enabled during travel, idle time and CEs while automation is running. Stopping attempts to restore the previous preset.

> [!IMPORTANT]
> Built against Korean Dalamud API 15. Travel, CE registration and entry, and the return trip have not been verified in game. Watch the recruitment window and your character on the first run.
>
> **Closing the window leaves automation running.** Use `/bzkr stop` to stop it.

### Changes in 0.4.0

- Open the main window with `/bzkr` and the separate settings window with the cog or `/bzkr config`. Check the activities to include. Bulk changes only affect the filtered list.
- After dismounting, the plugin searches toward the center of the skirmish. It retries a stalled approach after 4.5 seconds. It waits for new targets after joining.
- The default skirmish mode is Manual. Henched remains available under **전투**. At or below 55% HP in a skirmish, the plugin can request three seconds of single-target mitigation from RSR at most once every 15 seconds. The rotation decides which actions it can use.
- Optional [BossMod Reborn](https://github.com/FFXIV-CombatReborn/BossmodReborn) movement presets handle skirmish positioning and evasion. When BMR reports danger, pursuit pauses until the danger has cleared for 1.2 seconds. Avoidance depends on BMR support for each mechanic. Disable separate AI following.

### Travel and participation

- The current route stays active while the ground immediately ahead is safe. Late routes that turn you back or avoid a mob that has moved away are discarded.
- Trips of 20 m or more can use your selected mount or Mount Roulette. Disable **이동 시 자동 탑승** to mount manually.
- New skirmishes default to at most 85% progress and at least 60 seconds remaining. Edit the limits and exclusion list under **자동 모드**.
- Before joining, the plugin can try up to two short detours. An unreachable skirmish becomes eligible again after three seconds.

### Features

| Feature | How it works |
| --- | --- |
| **Skirmishes** | The plugin checks skirmish ID and attack eligibility, then keeps the selected RSR mode active between targets. |
| **Critical Engagements** | Registration is immediate. The plugin tries to enter as soon as admission opens, waiting until the last ten seconds only during a live skirmish. It switches to RSR Auto once the battle is active and the player is inside the arena. Duels and raids are excluded. |
| **Return to camp** | After a CE outside your chosen area, the plugin tries to use Return and travel back via the aethernet once combat ends. |
| **Detours** | The avoidance radius defaults to 16 m. Set it to 0 to disable detours. Actual detection ranges vary. |

### Installation

1. Install [Rotation Solver Reborn](https://github.com/FFXIV-CombatReborn/RotationSolverReborn), [vnavmesh](https://github.com/awgil/ffxiv_navmesh) and [Lifestream](https://github.com/NightmareXIV/Lifestream).
2. Follow the [repository setup instructions](../../README.md#english). If you already use this repository for LogMimic, skip this step.
3. Disable any development copy, then search for **보즈야 전선 도우미 KR** in `/xlplugins`. Install it, open `/bzkr config` and select **플러그인 연동 → 연동 점검** to check the integrations.

### Getting started

Turn off RSR, automatic RSR startup and other combat or movement automation. Area attacks can still hit unrelated enemies. On supported RSR builds, `/rotation Settings AoEType Off` disables area attacks, including in CEs.

Enter either zone and open `/bzkr`. **Selecting an unlocked aetheryte starts automation immediately.** Stopping the plugin does not cancel a submitted registration or a transfer already queued in Lifestream.

### Commands

| Command | Function |
| --- | --- |
| `/bzkr` | Toggle the main window |
| `/bzkr config` | Open settings |
| `/bzkr stop` | Stop movement and combat automation |

### Before you play

Overlapping recruitment windows or unfamiliar prompts may require manual input. Area selection uses the IDs of 58 skirmishes and 24 CEs. Sight, sound and magic detection are estimated. NPC interactions and item turn-ins are unsupported. Avoidance depends on the mechanics detected by BossMod Reborn. Third-party tools and automation may result in account penalties.

### Support

Report issues on [GitHub Issues](https://github.com/Beneficial-Pea/DalamudPlugins/issues). Include BozjaKR in the title, the zone, area, event name, what happened and the status shown in the plugin window.

---

<details>
<summary>빌드 환경 · 테스트 기록 · 소스 및 라이선스 / Build, tests and license</summary>

한국용 pulip/Dalamud 15.0.4.2-19-g3e17d2743 (게임 버전 2026.11.25.0000.0000), .NET SDK 10.0.301 기준입니다. 한국 런처의 API와 FFXIVClientStructs 버전이 다르면 클라이언트가 종료될 수 있으므로 로드하지 마세요.

연동에 필요한 기능은 RSR의 `ChangeOperatingMode`와 `Manual`, vnavmesh의 `Nav.PathfindAvoid`, Lifestream의 `AethernetTeleportByPlaceNameId`입니다. 상태창의 RSR 표시는 플러그인이 보낸 요청을 기준으로 합니다. 돌발 인식이 끊기면 대상을 비웁니다. 돌발 목록에서 사라졌을 때는 최대 6.5초, 목록에는 남아 있지만 참가 ID가 끊겼을 때는 최대 15초 동안 설정한 모드를 유지합니다. 완료가 확인되면 바로 해제합니다.

### 소스와 재빌드

.NET 10 SDK로 [src](src/)에서 아래 명령을 실행합니다. DalamudLibPath는 현재 클라이언트와 일치하는 Dalamud.dll 등이 있는 폴더입니다.

    dotnet build BozjaKR -c Release -p:DalamudLibPath="D:/Dalamud/dev"
    dotnet run --project Tests
    dotnet run --project Smoke -- "D:/Dalamud/dev" BozjaKR/bin/Release/net10.0/BozjaKR.dll

BozjaKR은 [AGPL-3.0](LICENSE)으로 배포합니다. [개발 참고 자료 및 라이선스](NOTICE.md)에서 출처를 확인할 수 있습니다. 게임과 외부 플러그인의 라이브러리는 배포 파일에 포함하지 않습니다.

- [Ocelot cd9742f](https://github.com/OhKannaDuh/Ocelot/tree/cd9742fc15a162fd9b9f5fc5579d0030c90ced4c) · UI 테마와 위젯을 수정해 사용했습니다. [MIT 라이선스](Ocelot-LICENSE.txt)
- [BossMod Reborn 30dea8f](https://github.com/FFXIV-CombatReborn/BossmodReborn/tree/30dea8fa2589a7c1a0fcc6ee1a3a640ac5d9959f) · 이동 프리셋 및 위험 위치 IPC
- https://github.com/FFXIV-CombatReborn/RotationSolverReborn
- https://github.com/awgil/ffxiv_navmesh
- https://github.com/NightmareXIV/Lifestream (CustomAethernet 거점 좌표, IPC)
- https://github.com/aers/FFXIVClientStructs
- https://github.com/xivapi/ffxiv-datamining (DynamicEvent, MapMarker)
- [Botja f25c557](https://github.com/solenmingco/Botja/tree/f25c55721ffd2225a2cfb0d2a547c833ed6a5a1a/Botja/Services) · 구역별 활동 ID와 몹 감지 분류 참고. 이동 제어는 BozjaKR의 Travel.cs에서 처리합니다.

### 0.5.0 검증 범위

[로직 테스트 478개](verification/test0500.txt)와 [한국판 Dalamud 15.0.4.2 모의 점검 57개](verification/smoke0500.txt)를 통과했습니다. 왕복 감지, 경로 재사용 전 위험 확인, 돌발 선택, 집결과 취소, 저장 지점 두 곳 순환, 지점별 마릿수와 행동 기록을 검사했습니다. 비상 교전 입장 시점과 우회 탐색 제한도 다시 확인했습니다. 실제 게임에서의 이동과 몹 추적 거리, 창 표시와 한국어 버튼 동작은 아직 확인하지 못했습니다.

### 0.4.17 검증 범위

[로직 테스트 442개](verification/test0417.txt)와 [한국판 Dalamud 15.0.4.2 모의 점검 53개](verification/smoke0417.txt)를 통과했습니다. 일반 돌발 종료 시 즉시 입장, 돌발 참여 중 10초 전 입장, 요청 재시도와 전장 도착 전 Auto 차단을 검사했습니다. 모의 경로 응답이 없을 때 탐색은 950~1,000ms에 끝났습니다. 실제 게임에서의 버튼 동작과 이동 시간은 아직 확인하지 못했습니다.

### 0.4.16 검증 범위

[로직 테스트 418개](verification/test0416.txt)와 [한국판 Dalamud 15.0.4.2 모의 점검 51개](verification/smoke0416.txt)를 통과했습니다. 탐색 반경과 이동 제한, 다섯 마리 몰이, 체력과 시간에 따른 중단, 기존 설정 보존을 검사했습니다. 실제 게임에서 몹별 추적 거리는 확인하지 못했습니다.

### 0.4.15 검증 범위

[로직 테스트 410개](verification/test0415.txt)와 [한국판 Dalamud 15.0.4.2 모의 점검 48개](verification/smoke0415.txt)를 통과했습니다. 이전 돌발 정보가 남은 경우와 하피 부근에서 경로 탐색이 실패하는 경우를 가정해 ‘화려한 첫선 → 술사대대의 반격’과 ‘술사대대의 반격 → 사제의 연’ 양쪽의 이동 명령을 확인했습니다. 실제 게임에서의 이동과 몹 반응은 아직 확인하지 못했습니다.

### 0.4.14 검증 범위

- 한국용 Dalamud 15.0.4.2 기준으로 [로직 테스트 403개](verification/test0414.txt)와 [모의 점검 41개](verification/smoke0414.txt)를 통과했습니다.
- 반경 22m 안에서 원거리 기술로 네 마리를 순서대로 당기는 상황과 첫 몹 인식 지연, 하차, 경로 실패 후 다른 대상 선택을 모의했습니다.
- 자트노르 3구역의 지도 지점 12개로 거리만 비교했을 때 접근 가능한 출발지와 대상 조합은 18개에서 38개로 늘었습니다. 실제 몹 종류와 배치, 장애물, 원거리 기술 사용은 게임에서 확인하지 못했습니다.

### 0.4.13 검증 범위

- 한국용 Dalamud 15.0.4.2 기준으로 [로직 테스트 387개](verification/test0413.txt)와 [모의 점검 41개](verification/smoke0413.txt)를 통과했습니다.
- 참가 취소 버튼을 확인한 뒤 43초간 표시가 유지되는지, 여러 모집 행이 섞이지 않는지, 남은 시간이 11초에서 10초로 바뀔 때 입장을 요청할 수 있는지 검사했습니다.
- 모의 RSR 명령은 일반 교전 Manual → 입장 대기 Off → 전장 안에서 전투 시작 Auto → 이탈 Off 순서였습니다. 실제 한국 서버의 버튼 구조와 전장 좌표는 확인하지 못했습니다.

### 0.4.12 검증 범위

- 한국용 Dalamud 15.0.4.2 기준으로 [로직 테스트 369개](verification/test0412.txt)와 [모의 점검 39개](verification/smoke0412.txt)를 통과했습니다.
- 첫 몹부터 네 번째 몹까지의 대상 변경, 첫 몹 이탈, 반경을 벗어나는 우회 경로, 체력과 시간 제한, 전투 중 추가 몰이 방지를 검사했습니다.
- 한국 서버에서의 추적 거리, 실제 기술 사용과 광역기 선택은 확인하지 못했습니다.

### 0.4.11 검증 범위

- 한국용 Dalamud 15.0.4.2 기준으로 [로직 테스트 345개](verification/test0411.txt)와 [모의 점검 38개](verification/smoke0411.txt)를 통과했습니다.
- ‘화려한 첫선’ 종료 후 다음 돌발 선택, 우회 응답 지연과 늦게 도착한 경로 무시, 진입 지점 변경, 두 모드의 독립 실행과 6개 구역의 몹팜 순환을 검사했습니다.
- 실제 한국 서버에서 지형, 몹 분포, 이동 지연과 어그로 여부는 확인하지 못했습니다.

### 0.4.10 검증 범위

- 한국용 Dalamud 15.0.4.2 기준으로 [로직 테스트 294개](verification/test0410.txt)와 [모의 점검 33개](verification/smoke0410.txt)를 통과했습니다.
- 평지에 일반 몹 5마리를 배치한 모의 상황 240개에서 진입 지점까지의 모든 구간을 검사했습니다. 161개는 직선으로, 79개는 우회해서 설정한 감지 범위를 피했습니다. 별도로 순찰 방향 전환, 하차 직전 접근, 진입 지점이 모두 막힌 상황과 굽은 길의 장판을 검사했습니다.
- 실제 게임의 높낮이, 감지 판정과 회피 성공률은 검증하지 못했습니다. 광역 공격에 일반 몹이 맞거나 몹이 갑자기 방향을 바꾸면 어그로가 생길 수 있습니다.

### 0.4.9 검증 범위

- 한국용 Dalamud 15.0.4.2로 빌드했습니다. [로직 테스트 269개](verification/test049.txt)와 [모의 점검 33개](verification/smoke049.txt)를 통과했습니다.
- 구역별 시작과 거점 이동, 자동 탑승 재시도, 참가 유지, 연결 대상 판독, 차단 순서와 임시 필터 복원을 점검했습니다. 실제 게임에서의 이동, 한국어 몬스터 이름, 보호 연결, 기술 발동과 RSR 버전별 동작은 아직 확인하지 못했습니다.

### 0.4.8 검증 범위

- [독립 로직 테스트 211개](verification/test048.txt) · [한국용 라이브러리 및 메인 창 모의 검사](verification/smoke048.txt)
- 로딩과 컷신 대기, 두 지역 입장 시 메인 창 열기, 간략히 설정 유지, 창 닫기, 같은 지역 내 이동, 재입장과 자동 열기 해제를 모의했습니다. 실제 게임에서의 화면 표시는 아직 확인하지 못했습니다.

### 0.4.7 검증 범위

- [독립 로직 테스트 211개](verification/test047.txt) · [한국용 라이브러리와 모의 전송 검사](verification/smoke047.txt)
- 교환 조건, 메뉴 판별, 잘못된 수량과 중복 확인 차단, 전과 차감 검증, 자트노르 3구역과 시작 진지 사이의 왕복을 모의했습니다. 실제 한국어 대화창과 게임 내 교환은 확인하지 못했습니다.

### 0.4.6 검증 범위

- [독립 로직 테스트 192개](verification/test046.txt) · [한국용 라이브러리 및 이동 모의 검사](verification/smoke046.txt)
- 두 지역의 시작 거점에서 3구역을 선택하고, 에테라이트 접근과 전송 요청, 로딩 후 목적지 도착과 대기까지 모의했습니다. 실제 게임에서 이동과 전송은 아직 확인하지 못했습니다.

### 0.4.5 검증 범위

- [독립 로직 테스트 179개](verification/test045.txt) · [한국용 라이브러리 및 설정창 모의 검사](verification/smoke045.txt)
- 입장, 로딩, 컷신, 창 닫기, 같은 지역 내 이동, 재입장, 자동 열기 해제와 재로그인을 모의했습니다. 설정창을 열어도 사냥이나 RSR이 시작되지 않는지 확인했습니다. 실제 게임에서는 아직 확인하지 못했습니다.

### 0.4.4 검증 범위

- [독립 로직 테스트 179개](verification/test044.txt) · [한국용 라이브러리 및 모의 서비스 검사](verification/smoke044.txt)
- 남부전선 10개와 자트노르 12개 연계의 몹 이름 및 교전 순서를 공개 공략과 대조했습니다. 일반 긴급 교전 24개가 포함되며 일기토와 공성전은 제외합니다.
- 평지에서 직선 100m의 한가운데에 반경 16m 청각형 몹을 놓았을 때 이론상 최단 거리는 105.17m, 계산한 거리는 105.67m였습니다. 몹 네 마리를 배치한 모의 경로 120개도 검사했습니다. 실제 지형과 서버 판정에 따라 결과가 달라집니다.

### 0.4.3 검증 범위

- [독립 로직 테스트 148개](verification/test043.txt) · [한국용 라이브러리 및 모의 서비스 검사](verification/smoke043.txt) · [창 크기 조절 모의 검사](verification/layout043.txt)
- Dear ImGui 1.88에서 일반·간략히 모드의 배치를 재현해 UI 배율 6가지에서 모서리를 드래그하고 금색 테두리와 좌우 여백을 검사했습니다. 실제 게임 화면에서는 확인하지 못했습니다.

### 0.4.2 검증 범위

- [독립 로직 테스트 138개](verification/test042.txt) · [한국용 라이브러리 및 모의 서비스 검사](verification/smoke042.txt)
- 준비 신호와 연계 예측의 우선순위, 만료와 취소, 보모리 프리셋 유지, 지정 탈것, 진입 지점 변경, 일반 몹 우회를 모의했습니다. 실제 게임의 돌발별 신호 시점과 이동 결과는 검증하지 못했습니다.

### 0.4.1 검증 범위

- [독립 로직 테스트 94개](verification/test041.txt) · [한국용 라이브러리 및 모의 서비스 검사](verification/smoke041.txt)
- Dear ImGui 1.88에서 카드 배치를 따로 재현해 창 너비와 UI 배율, 스크롤바 유무에 따른 좌우 여백을 검사했습니다. 실제 게임 화면은 확인하지 못했습니다.

### 0.4.0 검증 범위

- [독립 로직 테스트 94개](verification/test04.txt) · [한국용 라이브러리 및 모의 서비스 검사](verification/smoke04.txt)
- 연속 장판과 위험 신호 누락, 하차 후 탐색, 전투 이동 정체, 활동 선택, Manual 유지, 단일 방어 요청을 모의했습니다. 실제 게임의 회피 성공이나 논글쿨 사용은 확인하지 못했습니다.

### 0.3.0 검증 범위

- [독립 로직 테스트 60개](verification/test03.txt) · [한국용 라이브러리 및 모의 서비스 검사](verification/smoke03.txt)
- 정상 이동 120초를 모의한 테스트에서는 경로를 한 번만 적용했습니다. 실제 캐릭터의 프레임별 움직임을 측정한 결과는 아닙니다.

- 한국용 배포본 출처 https://github.com/pulip/dalamud-distrib/tree/main/kr
- 사용한 배포 메타데이터는 verification/kr-version.json에 포함했습니다. 배포본 latest.7z의 MD5가 메타데이터와 일치했습니다. KR용 라이브러리는 재배포하지 않습니다.
- Tests는 돌발 ID, 모드 유지, 교전 신청·입장 시점, 이동 중 경로 대체, 구역 판정 등 독립 로직을 검사합니다. Smoke는 실제 BozjaKR.dll과 한국용 Dalamud 어셈블리를 로드한 뒤 모의 서비스로 생성자, 이벤트 등록·해제, IPC 유무, RSR 명령 순서를 검사합니다.
- 0.4.0의 모의 요청 3, 1, 0은 각각 Manual, Auto, Off입니다. 0.3.0은 Henched(5)를 사용했습니다. 비교한 소스 커밋은 RotationSolverReborn 3ed2d39, vnavmesh 38d2a24, Lifestream d478087입니다. 세 외부 플러그인과 실제로 통신하는 테스트는 아닙니다.
- 게임 프로세스가 필요한 모집창 클릭, 이동 결과, 데존, 에테라이트 전송, 논글쿨은 검증 대상에 포함되지 않았습니다. 테스트 결과는 [verification](verification/) 폴더에 있습니다.

</details>

[↑ 한국어](#한국어) · [↑ English](#english) · [플러그인 목록](../../README.md)
