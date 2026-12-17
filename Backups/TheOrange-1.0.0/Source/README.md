# The Orange 1.0.0 · 첫 플레이 버전

이 폴더가 Unity 프로젝트 루트다. **Unity 6000.3.29f1**에서 [Orchard.unity](Assets/TheOrange/Scenes/Orchard.unity)를 열고 재생한다. 에디터 메뉴의 **Tools → The Orange → Play Orchard**를 사용해도 된다.

위로 드래그하면 조준선이 나타난다. 손을 떼면 공이 위쪽 벽돌로 날아간다. 공이 날아가는 동안 아래 상자를 좌우로 밀어 같은 과일 두 개를 붙인다. 공 추가, 위력 강화, 상자 확장으로 다음 턴을 준비한다.

## 소스 찾기

| 내용 | 파일 |
|---|---|
| 턴, 재화와 성장 | [Orchard.cs](Assets/TheOrange/Runtime/Model/Orchard.cs) |
| 조준선과 공의 반사 | [Ricochet.cs](Assets/TheOrange/Runtime/Model/Ricochet.cs) |
| 과일 합체, 반동과 넘침 판정 | [Basket.cs](Assets/TheOrange/Runtime/Model/Basket.cs) |
| 드래그, 터치, 일시 정지 | [OrangeGame.cs](Assets/TheOrange/Runtime/OrangeGame.cs) |
| 플레이판, UI, 사운드, 저장 | [Runtime](Assets/TheOrange/Runtime) |
| 씬과 에셋, 에디터 빌드 코드, 테스트 | [TheOrange](Assets/TheOrange) |
| 삽화 생성기와 글꼴 | [art.cjs](OrangeKit/art.cjs) · [Jua OFL](OrangeKit/Fonts/OFL.txt) |

## 테스트와 빌드

이 폴더를 작업 경로로 한다. Unity 에디터에서 프로젝트를 닫고 macOS 터미널에서 필요한 명령을 실행한다. Mac은 macOS Build Support, Android는 같은 에디터 버전의 Android Build Support와 SDK, NDK, OpenJDK를 사용한다.

```sh
./OrangeKit/unity.sh edit
./OrangeKit/unity.sh play
./OrangeKit/unity.sh mac
./OrangeKit/unity.sh android
```

- Mac 출력은 `Builds/Mac/TheOrange.app`, APK 출력은 `Artifacts/Candidate/TheOrange.apk`다. 에디터를 열어 둔 경우 **Tools → The Orange**의 빌드 명령을 쓴다.
- Android ID는 `com.gghf.theorange`, 버전 코드는 1이다. 후속 버전과 ID가 같다. 최신 버전을 사용 중인 기기에서는 별도 테스트 에뮬레이터를 권장한다. 앱을 삭제하면 해당 설치본에 저장된 데이터도 사라질 수 있다.
- 렌더링된 PNG와 스프라이트 목록을 포함한다. 아트를 수정할 때만 `npm ci --prefix OrangeKit`과 `node OrangeKit/art.cjs`를 실행한다. `./OrangeKit/unity.sh setup`은 씬을 다시 만들므로 수동 변경분을 먼저 보관한다.
- `./OrangeKit/probe.sh shots 5`는 발사 각도 151개에서 예상 첫 타격과 실제 판정을 대조한다. `./OrangeKit/probe.sh compare 8 60`은 여섯 가지 전략을 시드 8개에서 최대 60턴씩 비교한다.

## 복원과 대조

기존 첫 플레이 버전 스냅샷에서 게임 코드와 씬, 메타 파일, 아트, 에디터 빌드 코드, Unity 테스트, 삽화 생성기와 시뮬레이션 코드를 가져왔다. 공통 Unity 설정과 패키지, 글꼴 및 명령줄 도구를 함께 구성하고 최초 빌드 코드에 따라 앱 버전과 Android 버전 코드를 복원했다.

복원 시 EditMode 28개와 PlayMode 1개를 통과했다. 테스트 화면 30장과 다시 생성한 아틀라스, 아이콘, 스프라이트 목록이 최초 자료와 바이트 단위로 일치했다. Mac 빌드 후 아래 명령으로 기존 앱과 대조할 수 있다.

```sh
(cd .. && shasum -a 256 -c SHA256SUMS)
mkdir -p Artifacts
first_play=$(mktemp -d "$PWD/Artifacts/FirstPlay.XXXXXX")
ditto -x -k ../TheOrange-1.0.0-macOS.zip "$first_play"
python3 OrangeKit/compare_mac.py "$first_play/TheOrange.app"
```

비교 도구는 모델 65개와 런타임 114개 메서드의 중간 명령어, 상수 및 씬을 포함한 데이터 파일 12개를 대조한다. 빌드 식별자와 정적 데이터의 기준 주소 차이는 제외한다. 엔진 바이너리와 앱 서명은 이 비교 범위에 포함하지 않는다.
