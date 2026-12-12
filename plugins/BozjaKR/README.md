# BozjaKR 0.2.0 한국어 실험판

한국 클라이언트에서 실행 검증 전입니다. 한국용 pulip/Dalamud 배포본 15.0.4.2-19-g3e17d2743 (API 15, 게임 버전 2026.11.25.0000.0000)과 .NET SDK 10.0.301로 빌드했습니다. 다른 한국용 배포판과의 호환성은 확인되지 않았습니다. 한국 런처의 API와 FFXIVClientStructs 버전이 다르면 로드하지 마세요. 구조체가 맞지 않으면 클라이언트가 종료될 수 있습니다. 외부 플러그인과 자동 플레이는 게임 운영정책에 따라 제재 대상이 될 수 있습니다.

## 시작
1. RotationSolver Reborn, vnavmesh, Lifestream을 설치합니다. RSR의 ChangeOperatingMode 및 Henched, vnavmesh의 Nav.PathfindAvoid, Lifestream의 AethernetTeleportByPlaceNameId가 필요합니다.
2. RSR을 끄고 다른 자동 전투·이동 도구 및 RSR 자동 시작 설정을 중지합니다. 주변 몹이 맞지 않도록 RSR에서 광역기를 끄세요. 지원 버전은 /rotation Settings AoEType Off 명령을 사용할 수 있습니다. 이 설정은 긴급 교전에도 적용됩니다. 플러그인은 RSR 광역기 설정을 바꾸지 않습니다.
3. `/xlsettings` → 실험적 기능에서 사용자 지정 플러그인 저장소에 `https://raw.githubusercontent.com/Beneficial-Pea/DalamudPlugins/main/pluginmaster.json`을 추가합니다. 이미 LogMimic을 이 주소로 설치했다면 그대로 사용하세요. `/xlplugins`에서 **보즈야 전선 도우미 KR**을 검색해 설치하세요. 개발 플러그인으로 등록했던 버전은 먼저 비활성화하세요.
4. 남부전선 또는 자트노르 고원에서 /bzkr 를 입력합니다. 먼저 **연동 점검**을 눌러 세 플러그인의 IPC 등록 여부를 확인하세요. 이 점검은 기동 상태와 채널 유무를 검사하며 실제 이동과 공격은 하지 않습니다. 해금한 에테라이트 버튼을 누르면 즉시 자동화가 시작됩니다. 창을 닫아도 계속됩니다. /bzkr stop 으로 중지합니다. 이미 접수된 교전 신청과 Lifestream 전송은 취소되지 않습니다.

## 동작과 확인할 사항
- 시작 지점에서 가까운 에테라이트로 접근합니다. 주변에 없으면 데존을 시도합니다. 보즈야 1구역은 시작 거점, 2구역은 동·서쪽 중 선택, 3구역은 북쪽으로 분류했습니다. 자트노르는 남부·서부·북부로 나눴습니다. 좌표 경계는 근삿값입니다.
- 구역 안에서 진행 중인 가까운 돌발 하나를 유지합니다. 대상은 선택 ID, 현재 참가 ID, 몹 ID가 전부 일치하는 적으로 제한합니다. NPC 대화나 물자 납품은 지원하지 않습니다. 도보 이동을 사용합니다. 몹을 직접 선택하는 것과 광역 피해는 별개입니다.
- Henched는 돌발당 한 번 요청합니다. 몹이 없어도 유지하며 현재 돌발 인식이 끊긴 동안 대상을 비웁니다. 3.5초 연속 이탈, 사망, 중지 시 해제합니다. 실제로 적용된 RSR 상태를 읽지는 않습니다. 상태창은 요청한 모드와 플러그인 로드 이후 누적 전송 횟수를 표시합니다. 같은 돌발에서 몹이 바뀌어도 전송 횟수는 그대로여야 합니다.
- 우회 반경은 기본 16m, 0이면 끕니다. 경로 앞 첫 위험 지점에 대해 경로를 새로 계산합니다. 여러 몹을 동시에 피하거나 시야·소리·레벨별 감지 거리를 정확히 판정하지 못합니다. 목적지 주변에서는 우회가 제한됩니다.
- 일반 긴급 교전은 약 0.1초 간격으로 모집을 살피고 신청을 시도합니다. 입장 가능 상태에서 잔여 1~10초에 입장을 시도합니다. 실제 교전 진입 후 Auto로 전환합니다. 다른 구역에서 끝나면 전투 해제 후 데존 및 선택 거점 전송을 시도합니다. 참가 추첨, 파티장 조건, 데존 재사용 시간, 미해금 거점에는 영향을 받습니다.
- 복수 모집, 지원하지 않는 버튼 문구, 교전명이 없는 확인창 등은 수동 조작이 필요할 수 있습니다. 첫 사용 시 모집창을 열고 상태창의 모집 정보와 남은 초를 비교하세요. 일기토와 공략전은 제외합니다. RSR Auto는 기믹을 회피하지 않습니다.
- 실제 한국 서버에서 몹 ID, 경계, 이동 품질, 긴급 교전 UI 이벤트와 타이머 단위, 데존 확인 문구, 에테라이트 상호작용은 미검증입니다. 이상 시 즉시 /bzkr stop 후 필요하면 /rotation Off 와 /vnav stop 을 사용하세요.

## 소스와 재빌드
.NET 10 SDK로 src에서 아래 명령을 실행합니다. DalamudLibPath는 현재 클라이언트와 일치하는 Dalamud.dll 등이 있는 폴더입니다.

    dotnet build BozjaKR -c Release -p:DalamudLibPath="D:/Dalamud/dev"
    dotnet run --project Tests
    dotnet run --project Smoke -- "D:/Dalamud/dev" BozjaKR/bin/Release/net10.0/BozjaKR.dll

독립 실행 플러그인으로 BOCCHI 설치는 필요하지 않습니다. 원본 BOCCHI 8ba4865의 돌발 선별과 모드 중복 방지 방식을 참고해 2026-12-12에 새로 작성한 한국어 보즈야 전용 구현입니다. AGPL-3.0으로 제공합니다. DLL에 게임 및 외부 플러그인 라이브러리를 포함하지 않았습니다.

- https://github.com/OhKannaDuh/BOCCHI
- https://github.com/OhKannaDuh/Ocelot
- https://github.com/FFXIV-CombatReborn/RotationSolverReborn
- https://github.com/awgil/ffxiv_navmesh
- https://github.com/NightmareXIV/Lifestream (CustomAethernet 거점 좌표, IPC)
- https://github.com/aers/FFXIVClientStructs
- https://github.com/xivapi/ffxiv-datamining (DynamicEvent, MapMarker)

## 0.2.0 검증 범위

- 한국용 배포본 출처 https://github.com/pulip/dalamud-distrib/tree/main/kr
- 사용한 배포 메타데이터는 verification/kr-version.json에 포함했습니다. 배포본 latest.7z의 MD5가 메타데이터와 일치했습니다. KR용 라이브러리는 재배포하지 않습니다.
- Tests는 돌발 ID, 모드 유지, 교전 신청·입장 시점, 이동 중 경로 대체, 구역 판정 등 독립 로직을 검사합니다. Smoke는 실제 BozjaKR.dll과 한국용 Dalamud 어셈블리를 로드한 뒤 모의 서비스로 생성자, 이벤트 등록·해제, IPC 유무, RSR 명령 순서를 검사합니다.
- Smoke에서 보이는 5, 1, 0은 각각 확인한 RSR 소스의 Henched, Auto, Off입니다. 비교한 소스 커밋은 RotationSolverReborn 3ed2d39, vnavmesh 38d2a24, Lifestream d478087입니다. 세 외부 플러그인과 실제로 통신하는 테스트는 아닙니다.
- 게임 프로세스가 필요한 모집창 클릭, 이동 결과, 데존, 에테라이트 전송, 논글쿨은 검증 대상에 포함되지 않았습니다. 테스트 결과는 verification 폴더에 있습니다.
