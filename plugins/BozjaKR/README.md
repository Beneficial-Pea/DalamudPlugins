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

### 0.4.11에서 달라진 점

돌발 하나를 끝내고 다음 돌발로 가는 길에 ‘우회 경로 탐색 중’이 오래 떠 있는 문제를 손봤습니다. 전에는 모퉁이 하나를 확인할 때마다 응답을 기다리는 시간이 새로 시작됐습니다. 이제는 한 번의 우회 탐색에 총 2.4초를 쓰고, 이미 안전한 길을 찾았다면 지름길을 확인하는 데는 최대 0.7초만 더 씁니다.

첫 우회 요청에 0.9초 동안 응답이 없으면 다른 길을 확인합니다. 우회 도중 6초간 제자리라면 해당 경로를 포기하고 돌발 진입 지점을 다시 고릅니다. 아직 길이 막혀 있다면 더 기다릴 수 있습니다. 늦게 도착한 이전 경로를 따라가거나, 확인하지 못한 길로 잡몹 사이를 가로지르지는 않습니다.

메인 창에 **자동 모드 시작**과 **몹팜 시작**을 따로 뒀습니다. 평소처럼 돌발을 돌 때는 자동 모드를 쓰시면 됩니다. 특정 몹만 잡으려면 [몹팜](#몹팜-사용법)에서 대상을 고르세요. 사냥 지점을 따로 찍지 않아도 밀집지를 찾아다닙니다.

### 0.4.10에서 달라진 점

돌발 바로 앞까지 잘 돌아가다가도 안으로 들어가는 순간 일반 몹이 따라붙는 경우가 있었습니다. 이번에는 진입 지점을 고를 때부터 탈것에서 내려 첫 대상을 잡으러 갈 때까지 주변 몹을 계속 살피도록 바꿨습니다.

- 중앙으로 가는 길이 막혀 있으면 돌발 안쪽에서 다른 진입 지점을 찾습니다. 한 번 고른 길이 여전히 안전하면 그대로 갑니다.
- 순찰하는 몹은 최근 이동 방향과 몸을 돌리는 방향을 살핍니다. 하차 직전에도 한 번 더 확인하고, 몹이 길을 가로지르면 이전 경로로 계속 달리지 않습니다.
- 돌발 몹 앞에 일반 몹이 바짝 붙어 있으면 옆이나 뒤에서 공격할 자리가 있는지 확인합니다. 마법 감지형도 돌발 진입과 전투 접근 중에는 피합니다.
- 보모리가 인식한 장판은 이동 경로의 굽은 구간까지 약 1m 간격으로 확인합니다.

**설정 → 이동 → 우회 반경**은 기존 값을 유지합니다. 기본은 16m이며 0으로 설정하면 일반 몹을 우회하지 않습니다. 들어갈 자리가 전혀 없으면 잠시 기다립니다. 참가 전에는 20초 동안 자리가 나지 않으면 해당 돌발을 60초간 건너뜁니다. 이미 참가한 돌발은 계속 확인합니다.

### 0.4.9에서 달라진 점

돌발 도중 다음 몹이 나오기를 기다리고 있는데 다른 돌발로 출발하던 문제를 손봤습니다. 이미 참가한 돌발은 잠깐 대상이 없거나 길이 막혀도 계속 진행합니다. 목록에서 사라지면 최대 15초 동안 다시 확인합니다. 현재 돌발 제외와 긴급 교전 자동 입장은 그대로 작동합니다.

- **시작**을 눌렀을 때 선택한 구역에 있다면 그 자리에서 돌발을 찾습니다. 남부전선과 자트노르 1·2·3구역 모두 적용됩니다. 에테라이트로 이동하고 싶을 때는 거점 이름을 직접 눌러 주세요.
- **이동 시 자동 탑승**을 켜 두면 20m 이상 이동할 때 지정한 탈것을 호출합니다. 처음에 탑승하지 못하면 최대 두 번 더 시도합니다. 교전 중에는 타지 않습니다.
- **Manual**은 참가 확인과 하차가 끝나면 첫 몹이 나타나기 전에도 켜집니다. 첫 대상과 다음 대상을 더 자주 확인하고, 같은 모드로 반복 전환하지 않습니다.
- **세살신**과 사역귀 코자가 선으로 연결되면 공격할 수 있는 코자부터 노립니다. 연결이 풀리면 세살신을 다시 우선합니다.
- **술사대대의 반격**에서 방어 역할은 바위사역마가 차단 가능한 기술을 시전할 때 말참견을 먼저 시도합니다. 말참견이 재사용 대기 중이면 비열한 기습을 시도합니다. 기절에 면역인 적은 비열한 기습으로 끊을 수 없습니다.

**설정 → 전투**에 두 기술을 아끼는 옵션이 추가됐습니다. 기본은 켜짐입니다. 일반 교전과 소환 몹 사냥 때 RSR의 두 기술에만 임시 대상 필터를 적용하고, 중지하거나 긴급 교전으로 전환하면 복원합니다. RSR 설정 파일은 바꾸지 않습니다. ‘RSR 자동 사용 제한 미지원’이 보이면 해당 버전의 RSR이 다른 적에게도 두 기술을 쓸 수 있습니다.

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

### 0.4.6에서 달라진 점

시작 거점에서 활동 구역을 눌러도 그 자리에 남아 있던 문제를 손봤습니다. 자트노르 고원에서 **3구역 아르마비르 진지**를 누르면 출발지 에테라이트까지 걸어가서 Lifestream으로 전송을 요청합니다. 목적지에 도착한 뒤 참여할 활동이 없으면 **3구역 에테라이트 · 돌발 대기**가 표시됩니다.

이미 ‘진행 중’인 구역도 다시 눌러 이동할 수 있습니다. 전송 요청을 보낸 직후에는 중복 요청을 막습니다. 목적지 에테라이트가 해금돼 있어야 하며, 이동이 끝나지 않으면 화면에 표시되는 단계와 Lifestream 상태를 확인해 주세요.

### 0.4.4에서 달라진 점

돌발로 가는 길에 몹이 여럿 있을 때 이동 경로를 손봤습니다. 몹 사이로 지나갈 수 있으면 그 틈을 이용하고, 시각으로 감지하는 몹은 등 뒤로 가깝게 지나갑니다. 지형에 막히면 반대쪽도 확인합니다. 안전한 길이 이어지면 한 번에 이동하도록 했습니다.

### 몹팜 사용법

1. 자동 모드가 실행 중이면 먼저 중지해 주세요. 두 모드는 동시에 실행되지 않습니다.
2. 메인 창의 **몹팜** 탭에서 구역과 몹을 고릅니다. 예를 들어 자트노르 고원에서 **3구역 → IV군단 헬다이버**를 선택하면 아래에 연계 교전이 표시됩니다.
3. **몹팜 시작**을 누르면 선택한 구역의 밀집지로 이동합니다. 이미 그 구역에 있다면 현재 위치에서 출발합니다. 자동 모드에 저장해 둔 거점은 그대로 남습니다.
4. 교전까지 이어서 하려면 시작 전에 **선택한 연계 돌발·긴급 교전 참가**를 켜 주세요. 제외해 둔 교전은 계속 제외됩니다. 연계 교전이 사라지면 후속 교전을 90초간 기다립니다. 옵션을 끄면 선택한 몹만 사냥합니다.

**한 곳에 계속 머무른다면** 설정 → 소환 몹 사냥에서 저장한 지점이 있는지 확인해 주세요. 저장한 지점이 있으면 그곳에서 반경 65m 안의 대상을 기다립니다. **지점 해제**를 누르고 다시 시작하면 밀집지를 순환합니다.

밀집지에 도착해서 6초 동안 대상이 보이지 않으면 다음 지점으로 이동합니다. 몹팜은 RSR Manual을 사용하며, 선택한 몹과 이름이 같아도 돌발에 속한 몹은 대상으로 잡지 않습니다. 서버의 누적 처치 수와 재등장 시각은 확인할 수 없어 교전이 바로 열리지 않을 수 있습니다.

남부전선의 순환 순서는 [BozjaBuddy의 A·B·C·D 동선](https://github.com/kaleidocli/BozjaBuddy/blob/979dd4a5fac436e1045791b1d45d9518e9d1d6fc/BozjaBuddy/db/img/farm_cluster_1.png)을 참고했습니다. 두 지역의 밀집지 34곳은 [xivfo 지도](https://github.com/ClassicRagu/xivfo/tree/ff154e5f73f08816f83ae7b80c9399e161d5efc0/src/static/bozja/Farming/Fragment_Map)의 IV군단 위치 330개를 묶어 추정했습니다. 지도만으로는 어떤 종류가 있는지 알 수 없어 현장에서 지형과 대상 몹을 다시 확인합니다.

### 창 크기 조절

메인 창과 설정창을 더 작게 줄일 수 있도록 바꿨습니다. **오른쪽 아래 금색 모서리를 드래그**해 보세요. ‘간략히’를 켠 상태에서도 크기를 조절할 수 있습니다.

창을 줄여도 금색 테두리와 시작·중지 버튼은 그대로 남습니다. 내용이 길면 테두리 안에서 스크롤해 주세요. 실행 중에는 일반 모드와 간략히 모드에서 마지막으로 맞춘 크기를 각각 기억합니다. 모서리가 움직이지 않으면 달라무드 창 메뉴에서 고정이 켜져 있는지 확인해 주세요.

> [!IMPORTANT]
> 한국용 Dalamud API 15로 빌드한 **시험판**입니다. 실제 게임에서 이동 경로, 긴급 교전 신청·입장, 데존 후 복귀까지는 아직 확인하지 못했습니다. 처음에는 모집창과 캐릭터의 움직임을 함께 확인해 주세요.
>
> **창을 닫아도 계속 작동합니다.** 멈추려면 `/bzkr stop`을 입력하세요.

### 0.4.2에서 달라진 점

- **다음 돌발 미리 이동**은 빠른 설정에서 켜고 끌 수 있습니다. 기본은 켜짐입니다. 지금 참여할 돌발이 없을 때 선택한 구역에서 체크한 돌발만 찾아갑니다. 진행 중인 교전과 긴급 교전 입장이 우선입니다.
- **준비 중**은 게임 목록에 먼저 잡힌 돌발입니다. **연계 예상**은 선행 돌발 진행률이 95% 이상일 때 예상한 후속 돌발입니다. 남부전선 13쌍과 자트노르 1쌍을 반영했습니다. 예를 들어 자트노르에서 황금색 강화병 다음에는 강화병 부대의 강습을 예상합니다. ACT 설치는 필요 없습니다.
- 예상 위치 12m 안에서 시작을 기다립니다. 중앙이 막히면 주변의 안전한 지점을 고릅니다. 준비 신호는 최대 90초, 연계 예상은 마지막 단계 갱신 후 최대 45초까지만 유지합니다. 실제 돌발의 위치와 시작 여부가 확인되면 그 정보를 우선합니다. 모든 돌발의 출현 순서나 시간을 알 수 있는 기능은 아닙니다.
- **설정 → 이동 → 이동 시 자동 탑승** 아래에서 보유 탈것을 검색해 하나만 지정할 수 있습니다. 지정한 탈것을 쓸 수 없으면 걸어서 이동합니다. 무작위 호출을 선택하면 이전과 같이 작동합니다.
- **돌발 진입** 시 경계에서 바로 내리지 않고 안쪽이나 돌발 몹 가까이까지 이동합니다. 참가 ID가 늦게 잡히거나 경로가 막히면 다른 진입 지점 두 곳까지 시도합니다. 일반 교전 중에도 주변 일반 몹을 살피고 안전하게 접근할 수 있는 돌발 몹을 우선합니다.

### 0.4.0에서 달라진 점

- **설정창을 따로 뺐습니다.** `/bzkr`에서 자동 모드와 월드 탭을 볼 수 있습니다. 톱니바퀴나 `/bzkr config`로 설정을 열면 됩니다. 일반 교전과 긴급 교전 목록에서 **체크한 활동만** 자동으로 선택합니다. 이름이나 ID로 검색한 뒤 전체 선택을 누르면 지금 보이는 목록만 바뀝니다.
- **돌발 앞에 내려서 가만히 있던 경우**에는 안쪽까지 걸어가며 다시 찾습니다. 이미 참가한 돌발에서는 다음 대상이 나타날 때까지 기다립니다. 대상이 있어도 4.5초 동안 제자리라면 경로를 다시 잡습니다.
- **일반 교전은 Manual, 긴급 교전은 Auto**가 기본입니다. 일반 교전에서는 BozjaKR이 현재 돌발 ID와 공격 가능 여부를 확인해 대상을 잡습니다. 예전 모드는 **전투 → Henched**에서 선택할 수 있습니다. 대상이 바뀔 때마다 RSR을 끄지 않습니다.
- **생존기**는 일반 교전에서 전투 중 HP가 55% 이하일 때 RSR에 단일 방어를 3초간 요청합니다. 요청 간격은 최소 15초입니다. 기준 체력과 사용 여부는 전투 메뉴에서 바꿀 수 있습니다. 요청 표시만으로 실제 기술 사용을 확인할 수는 없습니다.

### 장판을 피하려면

[BossMod Reborn](https://github.com/FFXIV-CombatReborn/BossmodReborn)을 설치하고 **플러그인 연동**에서 보모리 연결과 위험 위치 조회 지원 여부를 확인해 주세요. **전투 → 보모리 상시 회피 및 전투 이동**은 기본으로 켜져 있습니다. 별도 AI 따라가기와 다른 자동 이동은 꺼 주세요.

자동 실행 중에는 이동하거나 기다릴 때와 긴급 교전 중에도 보모리의 회피 프리셋을 유지합니다. 일반 교전에서는 주변 일반 몹의 감지 범위를 피해 접근할 때만 추적을 경로 이동에 맡깁니다. 위험이 감지되면 적에게 붙는 동작을 빼고 보모리에 회피를 맡깁니다. 마지막 위험 신호가 사라진 뒤 1.2초간 기다렸다가 다시 접근합니다. 종료하면 기존 프리셋 복원을 시도합니다. 보모리에서 인식하지 못하는 장판이나 기절 중에는 피하지 못할 수 있습니다. 보모리가 없으면 기존 경로 이동만 사용합니다.

### 이동과 참여 조건

- 새 경로를 찾는 동안에는 기존 경로를 따라가되, 감지 범위에 들어가기 직전까지 길을 찾지 못하면 잠시 멈춥니다. 새 우회 경로가 늦게 도착해서 되돌아가야 하거나, 피하려던 몹이 이미 지나갔다면 새 경로를 버립니다.
- 20m 이상 이동할 때는 탈것을 호출하고 돌발 근처에서 내립니다. 직접 타고 싶다면 **이동 시 자동 탑승**을 꺼 주세요.
- **설정 → 자동 모드**에서 신규 돌발의 최대 진행률과 최소 남은 시간을 바꿀 수 있습니다. 기본값은 85%와 60초입니다. 이미 참가한 돌발은 끝까지 진행합니다.
- 길이 막혀도 계속 같은 곳으로 가지 않도록 정체가 이어지면 최대 두 번 경로를 다시 요청하고, 참가 전에 접근에 실패한 돌발은 60초 동안 건너뜁니다. 계속 빼고 싶은 돌발은 **현재 돌발 제외**를 눌러 주세요.

### 주요 기능

| 기능 | 동작 |
| --- | --- |
| **일반 돌발** | 현재 참여 중인 돌발에 속한 적만 대상으로 고릅니다. 선택한 RSR 모드를 유지해 몹이 바뀔 때마다 껐다 켜지 않도록 했습니다. |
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

- 시각형은 전방, 청각형은 주변을 살핍니다. 마법 감지형은 이동만 할 때 우회 대상에서 뺍니다. 분류와 감지 범위는 추정값입니다. 여러 몹이 모여 있거나 목적지 바로 옆에 있는 경우에는 어그로가 생길 수 있습니다.
- 모집이 여러 개일 때 교전명과 버튼을 짝지을 수 없거나 확인창에서 교전 이름을 찾지 못하면 직접 신청하거나 입장해야 할 수 있습니다. 긴급 교전 회피는 보모리가 인식하는 장판에 한정됩니다.
- 돌발 58개와 긴급 교전 24개는 이벤트 ID로 구역을 구분합니다. 목록에 없는 이벤트는 건너뜁니다. NPC 대화와 물자 납품은 지원하지 않습니다.
- 외부 플러그인 및 자동 플레이 사용은 게임 운영정책에 따라 제재를 받을 수 있습니다.

### 문의

오류가 나면 [GitHub Issues](https://github.com/Beneficial-Pea/DalamudPlugins/issues)에 **BozjaKR**을 제목에 넣어 남겨 주세요. 맵과 구역, 돌발 또는 교전 이름, 문제가 생긴 시점, 상태창에 표시된 내용을 함께 적어 주시면 확인에 도움이 됩니다.

---

## English

[Installation](#installation) · [Getting started](#getting-started) · [Commands](#commands) · [Support](#support)

**BozjaKR 0.4.11** is an experimental Dalamud plugin for the Bozjan Southern Front and Zadnor. Choose a farming area and the plugin looks for nearby skirmishes. It can also register for Critical Engagements (CEs) in other areas and try to return you to your chosen camp afterward.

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

Open **몹팜**, select the sector and enemy, then press **몹팜 시작**. A saved spot takes priority and restricts hunting to 65 m. Clear it with **지점 해제** in **설정 → 소환 몹 사냥** to resume patrols. The plugin checks the terrain and live enemy IDs at estimated pack locations, moving on after six seconds without a match.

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
- A persistent stall triggers up to two recovery attempts. An unreachable skirmish is skipped for 60 seconds only before joining.

### Features

| Feature | How it works |
| --- | --- |
| **Skirmishes** | The plugin checks skirmish ID and attack eligibility, then keeps the selected RSR mode active between targets. |
| **Critical Engagements** | The plugin attempts to register as soon as it detects recruitment and enter with 10 seconds remaining. It switches to RSR Auto on entry. Duels and raids are excluded. |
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
