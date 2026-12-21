# Flight 03 · Hull damage

[한국어 안내](#프로젝트-열기)

Open the `Unity` folder with Unity Hub and load [Flight.unity](../Unity/Assets/Scenes/Flight.unity) in Unity 6 `6000.0.85f2`. Press Play. The interface uses English by default.

| Input | Action |
| --- | --- |
| Enter / G | Board the ship or open the shipyard. In the yard, Enter starts a fresh flight and Esc discards edits. |
| WASD / mouse | Walk and look around. |
| E | Take or release the helm. W/S changes speed, A/D turns, Space/Left Ctrl changes altitude. |
| Q | Switch decks at the aft ladder. |
| C / F | Cycle through sections on the current deck. Face the selected section with F. |
| B / R | Start a three-second flyby or restore the selected section. |
| V / Esc | Switch camera or pause. |

## Damage drill

1. Stand on the red rug and press **F**, then **B**. Watch the galley lamp go dark and the kettle fall. Walk closer to hear the wind build. Step into the gap to test recovery.
2. The HUD shows the main deck on the left and the lower deck on the right. Each runs from stern to bow, with port above starboard. White outlines the selection. Red marks missing sections, amber marks an incoming hit and gray marks unpowered equipment.
3. Press **C** and **B** to open another section. **R** repairs only the selected opening. Move clear of furniture before restoring it. The center walkway, ladder and helm stay usable.
4. Break an aft main-deck section and step through. An intact lower floor catches you. An occupied landing redirects you to the aisle. Two aligned holes drop you overboard. You return to the main deck after 1.35 seconds.
5. For a power test, paste `SR1-B.....DL..GG..` in the yard and press Enter. At the ladder press **Q**, then **C** to select LOWER PORT 1. Break both generators in row 1 with **B**, **C**, **B**, waiting for each impact. The drive keeps running and the lift goes offline. Restore one generator to recover lift. Available power goes to main-deck slots first, then lower-deck slots, aft to bow and port before starboard. Damage never changes the saved plan.

Run `dotnet run --project Tests/Flight -c Release` from the repository root for the model checks. To check Unity objects, start Play before boarding, select SKYRAGE and run **Check flight scene** from the Sky Flight component menu. The scene check exercises every section. Visual quality and sound balance still need a listening and play test.

## 한국어 안내

창가의 빨간 주전자를 찾아보세요. 비행선이 움직이는 동안에도 식탁과 플레이어의 거리는 그대로 유지됩니다. 이 장면에서 확인할 것은 우측 구획이 뜯겨 나간 순간에도 남은 선실에서 계속 움직이고 조종할 수 있는지입니다.

## 프로젝트 열기

1. 저장소를 내려받고 Unity Hub에서 **Add project from disk**로 [Unity](../Unity) 폴더를 선택합니다. 저장소 루트의 소문자 `assets/`는 README 그림을 보관하는 폴더입니다.
2. 기준 에디터는 Unity 6 `6000.0.85f2`입니다. 첫 실행 시 패키지 관리자가 URP `17.0.4`와 의존성을 내려받습니다. [FlightSetup.cs](../Unity/Assets/Editor/FlightSetup.cs)가 기본 파이프라인이 비어 있을 때 렌더러와 파이프라인 에셋을 생성하고 등록합니다.
3. Project 창에서 [Assets/Scenes/Flight.unity](../Unity/Assets/Scenes/Flight.unity)를 열고 Play를 누릅니다. 편집 상태에는 SKYRAGE 오브젝트만 보입니다. 플레이를 시작하면 코드가 선체와 구름, 조명, 카메라를 생성합니다.
4. Game 창에서 Enter를 누르거나 화면을 클릭해 탑승합니다. 조작은 키보드와 마우스 기준이며 HUD는 영어입니다.

## 격납고

제목 화면이나 비행 중 **G**로 설계 화면을 엽니다. 편집하는 동안 진행 중인 비행은 멈춥니다. **Esc**로 취소하면 원래 비행을 그대로 이어갑니다. **Enter**로 적용하면 현재 도면을 장착한 새 비행이 시작됩니다. 기존 비행의 위치와 파손 상태는 초기화됩니다.

- **배치** — 왼쪽에서 층과 부품을 고르고 좌우 슬롯을 클릭합니다. 위쪽이 선수입니다. 기존 부품을 교체하면 이전 비용을 돌려받습니다. Remove를 선택한 뒤 슬롯을 클릭하면 비웁니다.
- **보기** — 우클릭 드래그로 회전하고 휠로 확대하거나 축소합니다. WASD로 시점을 이동하고 Home으로 초기화합니다. 주갑판 9칸과 하부 갑판 4칸을 각각 단면으로 확인합니다. 중앙 통로와 조타륜, 사다리, 우측 식탁 위치는 고정입니다.
- **편집** — Mirror는 맞은편에도 같은 변경을 적용합니다. 어느 한쪽이라도 제한을 넘으면 양쪽 모두 유지됩니다. Undo와 Redo로 최대 64단계를 오갑니다.
- **도면** — Save는 이 기기에 저장된 한 칸을 덮어씁니다. 다음 실행에서 G → Load로 불러옵니다. Copy로 복사한 도면 코드는 다른 PC에서 Paste로 불러올 수 있습니다. 잘못된 코드나 예산을 초과한 도면은 거부합니다. 저장과 탑승은 별개입니다.

기본 선체는 10,000크레딧 중 4,000을 사용합니다. 초기 부양 여유는 1,200kg, 전력 여유는 4이며, 기본 도면에는 침대 한 개가 들어 있습니다. 화분은 별도의 장식 예산 600을 사용합니다.

| 모듈 | 비용 | 무게 | 전력 | 시험 비행에서의 변화 |
| --- | ---: | ---: | ---: | --- |
| Bunk | 400 | 75kg | 0 | 이층 침대를 놓습니다. |
| Drive | 1,750 | 280kg | −3 | 최고 속도가 4m/s 증가합니다. |
| Generator | 900 | 230kg | +5 | 더 많은 동력 설비를 설치할 수 있습니다. |
| Lift | 1,200 | 120kg | −2 | 상승 및 하강 속도가 3m/s 증가합니다. |
| Fern | 장식 150 | 0kg | 0 | 화분을 놓습니다. |

**빠른 확인** — 기본 도면에서 주갑판에 Drive를 넣고 Lift를 추가하면 전력 부족 안내가 나옵니다. 하부 갑판에 Generator를 먼저 놓은 뒤 Lift를 추가하세요. Save → Enter로 탑승하고 선미에서 Q를 누르면 하부 갑판의 발전기를 볼 수 있습니다. 주갑판으로 돌아와 조종하면 최고 속도는 30m/s, 상승 속도는 17m/s입니다.

## 조작

| 키 | 동작 |
| --- | --- |
| G / Q | 격납고 열기 / 선미 사다리 앞에서 층 이동 |
| 마우스 / WASD | 둘러보기 / 시선을 기준으로 걷기 |
| E | 앞쪽 나무 조타륜에 다가가 조종 시작. 다시 누르면 진행 방향과 속도를 유지한 채 자리를 떠납니다. |
| 조종 중 W / S | 가속 / 감속. 기본 도면에서 정지부터 26m/s까지 조절합니다. |
| 조종 중 A / D | 좌우 선회 |
| 조종 중 Space / 왼쪽 Ctrl | 상승 / 하강. 고도 범위는 650~1,350m입니다. |
| C / F | 현재 층의 다음 구획 선택 / 선택한 곳 바라보기 |
| B | 파란 기체가 접근하고 3초 후 선택한 구획이 파손됩니다. 경고 중에는 선택이 고정됩니다. |
| R | 선택한 구획만 복구합니다. 추락 중이거나 가구가 생길 자리에 서 있으면 중앙 통로로 돌아온 뒤 다시 누릅니다. |
| V | 외부 관찰 카메라 전환. 관찰 중에는 현재 항로를 유지하며 이동과 조종 입력을 잠급니다. |
| Esc | 일시 정지 / 계속하기. 정지 중에는 마우스 잠금도 풀립니다. |

우측 상단 도면은 왼쪽이 주갑판, 오른쪽이 하부 갑판입니다. 각 층은 왼쪽에서 오른쪽으로 선미부터 선수까지 이어집니다. 위쪽 줄은 좌현, 아래쪽 줄은 우현입니다. 흰 테두리는 선택, 주황은 충격 예고, 빨강은 파손, 회색은 전력 부족을 뜻합니다.

선미 바닥이 무너졌을 때 아래층 바닥이 남아 있으면 아래층으로 내려갑니다. 착지 지점에 설비가 있으면 통로로 이동합니다. 두 층이 같은 위치에서 모두 뚫리면 추락한 뒤 주갑판으로 복귀합니다. 전력은 주갑판부터 하부 갑판 순서로, 각 층에서는 선미부터 선수 방향으로 좌현을 먼저 확인하며 배분합니다.

## 에디터에서 장면 연결 검사

Play를 누른 직후, 탑승하기 전에 Hierarchy에서 **SKYRAGE**를 선택합니다. Inspector의 **Sky Flight** 컴포넌트 메뉴에서 **Check flight scene**을 실행합니다. 이 검사는 제목 화면에서 14개 구획의 접근·파손·복구를 빠르게 재생합니다. 카메라와 셰이더, 오디오 채널 수, 적선 표시, 주전자와 조명, 파편이 상태에 따라 전환되는지 검사합니다. 통과하면 Console에 `SKYRAGE: flight scene check passed.`가 표시됩니다.

## 에디터에서 확인할 장면

- [ ] **출항** — 제목 화면 뒤에서 비행선과 주변 구름이 움직입니다. 탑승 후 정면으로 걸어 조타륜 앞에서 E를 누르면 HUD가 HELM으로 바뀝니다.
- [ ] **선회** — A나 D로 방향을 바꾸면서 상승합니다. E로 조종을 끝내고 뒤로 걸어도 기체가 계속 전진하며, 플레이어가 선체 밖으로 밀려나지 않습니다.
- [ ] **접근** — 선실 중앙의 붉은 러그 위에서 F를 누르면 창가의 주전자가 보입니다. B를 누른 뒤 경고 도중 Esc로 멈추면 카운트다운도 멈춥니다.
- [ ] **파손** — 파란 기체가 지나가면 우측 창틀, 바닥, 전등, 식탁이 사라집니다. 판자와 주전자가 떨어지고 바람 소리가 커집니다. 침대와 조타륜은 그대로 남습니다.
- [ ] **추락과 복구** — F로 파손 지점을 바라보고 W를 누릅니다. 떨어진 뒤 약 1.35초 후에 선미로 돌아옵니다. 식탁이 생길 자리에 서 있는 동안에는 HUD에 비켜 달라는 안내가 뜹니다. 중앙에서 R로 복원한 뒤 식탁을 통과하지 못하는지 확인합니다. B로 반복할 수 있습니다.

기본 렌더 파이프라인이 비어 있다면 Play를 종료하고 **SKYRAGE → Prepare flight**를 실행합니다. 마우스 입력이 동작하지 않으면 Game 창의 포커스와 Player Settings의 Active Input Handling이 Input Manager (Old) 또는 Both인지 확인합니다.

## 코드와 검증 범위

| 파일 | 책임 |
| --- | --- |
| [Blueprint.cs](../Unity/Assets/Scripts/Blueprint.cs) | 모듈 사양, 자원 제한, 편집 이력과 도면 코드 검증을 처리합니다. |
| [Shipyard.cs](../Unity/Assets/Scripts/Shipyard.cs) | 격납고 화면, 도면 저장과 공유를 담당합니다. |
| [Fittings.cs](../Unity/Assets/Scripts/Fittings.cs) | 단면 미리보기와 탑승 시 같은 좌표 및 모듈 모델을 사용합니다. |
| [Sections.cs](../Unity/Assets/Scripts/Sections.cs) | 구획 경계, 파손과 복구, 전력 재배분, 아래층 착지와 바람 세기를 계산합니다. |
| [FlightModel.cs](../Unity/Assets/Scripts/FlightModel.cs) | 조타 상태, 이동 범위, 고도와 속도, 충돌, 파손과 복구를 계산합니다. 플레이어의 X와 Z는 선체 기준 좌표입니다. |
| [SkyFlight.cs](../Unity/Assets/Scripts/SkyFlight.cs) | 입력을 처리하고 선체의 회전과 흔들림을 카메라에 반영합니다. 기체는 원점 근처에 두고 주변 풍경을 이동시킵니다. |
| [CabinArt.cs](../Unity/Assets/Scripts/CabinArt.cs) | 단순한 메시로 선실과 기낭을 구성하고 각 구획의 표시와 파편을 제어합니다. |
| [CabinSound.cs](../Unity/Assets/Scripts/CabinSound.cs) | 엔진음, 바람, 충격음을 합성합니다. |

저장소 루트에서 .NET 8 SDK로 아래 명령을 실행하면 Unity에 의존하지 않는 비행 모델을 검사합니다. 별도 테스트 패키지는 필요하지 않습니다.

```sh
dotnet run --project Tests/Flight -c Release
```

이 테스트는 실제 게임과 동일한 FlightModel.cs를 컴파일합니다. 좌표와 충돌, 조타 전환, 20~144fps에서의 파손 시점, 추락 복귀 중 항해 거리, 50회 연속 파손·복구, 다중 파손과 전력 재배분를 검사하고 실패하면 0이 아닌 종료 코드를 반환합니다. 화면, 소리, 에디터 패키지 로딩은 위의 장면별 점검 대상입니다.

현재는 고정된 선체 한 척과 독립적으로 파손되는 14개 구획으로 동작합니다. 적선의 경로와 충격 시점은 미리 정해져 있습니다. 구름과 섬은 배경이며, 물리 충돌은 선실의 평면 경계와 바닥 유무로 계산합니다. 선체 크기와 벽 편집, 자유 전투, 온라인 동기화와 크리처는 이후 개발 범위입니다.
