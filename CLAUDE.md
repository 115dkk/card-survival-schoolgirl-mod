# 여고생 모드 개발 메모

## 구조

- `src/Schoolgirl/Content.cs`: 캐릭터, 특성, 소지품, 도입부 정의. 원작 UniqueID도 여기에 있다.
- `src/Schoolgirl/Journal.cs`: 전용 일지의 쪽과 목표. 원작 관광객 일지와 기본 일지의 쪽을 복제해 배치를 물려받는다.
- `src/Schoolgirl/PrimitiveLook.cs`: '원시인 룩' 24시간을 틱마다 재는 패치.
- `src/Schoolgirl/Parachute.cs`: 낙하산을 다 잘랐는지 숨은 수치에 남기는 패치. 수치가 없던 판의 저장 파일도 처리한다.
- `src/Schoolgirl/RiceCulture.cs`: '쌀밥 문화권' 특성이 있으면 벼를 찾을 때 근시 보정을 빼는 패치.
- `src/Schoolgirl/GameData.cs`: 원작 데이터 찾기, 복제, 등록, 그림 불러오기.
- `src/Schoolgirl/ModLanguage.cs`: `lang/*.csv` 불러오기. 비행기 확장 모드에서 가져왔고 `\n` 처리를 추가했다.
- ModCore와 ModLoader는 쓰지 않는다.

## 규칙

- 카드, 특성, 캐릭터의 UniqueID는 저장 파일에 남으므로 바꾸지 않는다.
- 새 데이터는 원작 데이터를 복제해서 만든다. 빈 객체를 만들면 배열이 null이라 게임이 죽는다.
- 원작 데이터를 고치는 일은 `edits`에 넣어 새 데이터가 모두 만들어진 뒤에 한다.
- `Images/sua/`에는 sua에서 나온 그림만, `Images/`에는 직접 그린 그림만 둔다. 라이선스가 다르다.
- 원작 그림은 저장소에 넣지 않는다. 쓰려면 게임 안에서 참조한다(도입부 네 번째 장의 동굴 그림).
- 일지 과제는 끝낼 수 없게 되는 일이 없어야 한다. 교복을 버리지 못하게 한 것도 그 때문이다. 과제를 추가할 때는 이전 판의 저장 파일에서도 끝낼 수 있는지 확인한다.
- 원시인 룩에는 윗옷(직접 만든 셔츠 `ShirtCloth`, 티셔츠는 불허)이 반드시 들어간다. 학생 캐릭터에게 상의를 벗기는 과제로 되돌리지 않는다.
- 원시인 룩에서 걸쳐도 되는 것은 `PrimitiveLook.Tolerated`에 있고, 거기에 없으면 불허다. 체크리스트나 README에 허용 목록을 늘어놓지 않는다(소유자 결정).
- 뗏목 설계도는 `Bp_Raft.CompletedObjectives`의 목표 하나를 끝내야 열린다. '여고생의 해방'을 거기에 연결했다. 정착 엔딩의 집 표지판은 원작 조건(편안감, 120일, 결의)을 그대로 쓴다.
- 콜라 병에 상표 글자나 물결무늬를 그리지 않는다.
- sua의 `AGENTS.md`대로 학생 캐릭터이므로 노출이 생기는 자세나 구도를 쓰지 않는다.

## 빌드와 시험

```bash
dotnet build src/Schoolgirl -c Release                  # -p:Deploy=true를 붙이면 게임 폴더에 설치
python tools/smoke_test.py <복사본 폴더>                # 게임 복사본에서 메뉴부터 저장, 불러오기까지 자동 확인
```

`smoke_test.py`는 제품 이름을 바꾼 복사본을 쓰므로 실제 세이브와 스팀 업적에 영향을 주지 않는다. 화면은 `<복사본>/shots`에 남는다.

## 그림 다시 만들기

```bash
git clone https://github.com/youngbin201/sua <sua>
python tools/render_sua.py <sua> <렌더 폴더>            # 자세와 카메라는 tools/scenes.json
python tools/make_art.py <렌더 폴더>
```

pillow, numpy, playwright(chromium)가 필요하다. 교복은 하복이다. sua의 교복에는 니트 조끼가 있어서 `tools/summer_uniform.py`가 렌더링할 때만 조끼 텍스처를 흰 셔츠로 바꾼다.

## 머지와 릴리즈

PR은 `tools/smoke_test.py`와 CI(`release.yml`)를 통과하면 묻지 않고 머지한다. 저장소 소유자가 2026-12-25에 카드 서바이벌 모드 저장소의 머지를 상시 승인했다. main에 바로 푸시하지 않고 PR을 거친다.

머지하면 CI가 `Plugin.cs`의 버전으로 릴리즈를 만든다. 그러므로 모드 내용을 바꾸는 PR에서는 버전을 올려야 하고, 올리지 않으면 CI가 실패한다. 문서나 도구만 바뀐 머지는 릴리즈를 만들지 않는다. 릴리즈 본문은 `.github/release-notes.md`에 PR 제목 목록이 붙은 것이다.

CI에는 게임 파일이 없어 `stubs/`의 선언으로 빌드한다. 모드가 새로운 게임 형식이나 멤버를 쓰면 `stubs/Assembly-CSharp.cs`에도 추가하고 `python tools/check_stubs.py`로 게임 파일로 빌드한 것과 바이트까지 같은지 확인한다.
