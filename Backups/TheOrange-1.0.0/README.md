# The Orange · 첫 Mac 플레이 버전

2026년 12월 17일에 만든 **1.0.0** 실행본이다. 위쪽 벽돌에 공을 쏘고 아래쪽 상자에 떨어지는 과일을 합친다. 세 개의 구입 버튼이 있는 후속 바운스판은 별도로 관리한다.

**[Unity 소스 프로젝트](Source/)** · [게임 코드](Source/Assets/TheOrange/Runtime/) · [최초 씬](Source/Assets/TheOrange/Scenes/Orchard.unity) · [빌드와 원본 대조](Source/README.md)

Unity Hub에서 `Backups/TheOrange-1.0.0/Source`를 추가한다. Unity 6000.3.29f1에서 **Tools → The Orange → Play Orchard**를 누르면 첫 플레이 버전을 실행할 수 있다. 소스는 Git에서 개별 파일로 열고 수정할 수 있다.

## 당시 Mac 실행본

**[Mac 실행본 ZIP](TheOrange-1.0.0-macOS.zip)** · [SHA-256](SHA256SUMS)

- Unity 6000.3.29f1로 만든 macOS Universal 앱이다. Apple Silicon과 Intel을 지원한다.
- 원래 빌드의 파일 내용과 실행 권한을 보존했다. 앱 서명은 로컬 테스트용 ad hoc 방식이다. Apple 공증을 거치지 않아 외부에서 받은 파일의 실행을 macOS가 제한할 수 있다.
- GitHub에서 ZIP과 SHA256SUMS를 같은 폴더에 내려받고, 그 폴더에서 다음 명령을 실행한다. 기존 파일이 없는 새 폴더에 복원한다.

```sh
shasum -a 256 -c SHA256SUMS
ditto -x -k TheOrange-1.0.0-macOS.zip ./FirstPlay
codesign --verify --deep --strict --verbose ./FirstPlay/TheOrange.app
```

앱 ID는 `com.gghf.theorange`다. 앱 내부에 플레이어 세이브, Unity 편집기 캐시, 별도 인증서나 개인 키를 포함하지 않았다.
