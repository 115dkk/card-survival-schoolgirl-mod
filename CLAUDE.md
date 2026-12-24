# 여고생 모드 개발 메모

## 구조

- `src/Schoolgirl/Content.cs`: 캐릭터, 특성, 소지품, 도입부 정의. 원작 UniqueID도 여기에 있다.
- `src/Schoolgirl/GameData.cs`: 원작 데이터 찾기, 복제, 등록, 그림 불러오기.
- `src/Schoolgirl/ModLanguage.cs`: `lang/*.csv` 불러오기. 비행기 확장 모드에서 가져왔고 `\n` 처리를 추가했다.
- ModCore와 ModLoader는 쓰지 않는다.

## 규칙

- 카드, 특성, 캐릭터의 UniqueID는 저장 파일에 남으므로 바꾸지 않는다.
- 새 데이터는 원작 데이터를 복제해서 만든다. 빈 객체를 만들면 배열이 null이라 게임이 죽는다.
- 원작 데이터를 고치는 일은 `edits`에 넣어 새 데이터가 모두 만들어진 뒤에 한다.
- `Images/sua/`에는 sua에서 나온 그림만, `Images/`에는 직접 그린 그림만 둔다. 라이선스가 다르다.
- 원작 그림은 저장소에 넣지 않는다. 쓰려면 게임 안에서 참조한다(도입부 네 번째 장의 동굴 그림).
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

pillow, numpy, playwright(chromium)가 필요하다.

## 남은 일

- 전용 일지. 지금은 관광객의 일지와 안내서를 연결해 두었다(`CreateCharacter`).
