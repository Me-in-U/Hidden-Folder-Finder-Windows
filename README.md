<div align="center">
  <img src="HiddenFinder/Assets/app-icon.png" width="88" alt="Hidden Finder 아이콘" />
  <h1>Hidden Finder</h1>
  <p>보이지 않던 파일과 폴더를 한눈에.</p>
  <p>Windows 데스크톱 앱 | C# / WPF | .NET 8</p>
</div>

Windows의 **숨김 속성**이 설정된 파일과 폴더를 하위 디렉토리까지 검색하는 프로그램입니다. Windows 11 파일 탐색기를 참고한 화면에서 결과를 확인하고, 필터링하고, 저장할 수 있습니다.

![숨겨진 파일과 폴더 검색 결과](docs/search-results.jpg)

## 주요 기능

| 기능 | 설명 |
| --- | --- |
| 하위 폴더 검색 | 선택한 디렉토리 아래의 숨김 파일과 폴더를 재귀적으로 탐색 |
| 실시간 결과 | 검색 중에도 발견한 항목과 진행 상태 확인, 필요할 때 중지 |
| 결과 필터 | 이름 또는 전체 경로 검색, 폴더만 또는 파일만 표시 |
| 정렬 | 열 제목을 클릭해 이름, 종류, 크기, 수정 날짜 등으로 정렬 |
| 탐색기 연동 | 항목을 두 번 클릭해 해당 위치 열기, 우클릭으로 경로 복사 |
| CSV 저장 | 현재 필터와 정렬을 반영해 Excel에서 열 수 있는 UTF-8 CSV 저장 |

## 시작하기

Windows x64 환경에서 사용할 수 있습니다. 소스 저장소에는 실행 파일이 포함되지 않습니다. 아래 명령으로 독립 실행 배포본을 만들면 **대상 PC에 .NET을 별도로 설치할 필요가 없습니다.**

```powershell
dotnet publish HiddenFinder/HiddenFinder.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
.\dist\HiddenFinder.exe
```

빌드에는 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)가 필요합니다.

1. **폴더 선택**을 누르거나 상단 주소창에 검색할 경로를 입력합니다.
2. **검색 시작**을 누릅니다. 검색 중 **중지**하면 그때까지의 결과가 남습니다.
3. 결과 검색창과 항목 종류 필터로 원하는 항목을 찾습니다.
4. 항목을 두 번 클릭해 위치를 열거나 **CSV 저장**으로 결과를 내보냅니다.

명령줄에서 시작 위치를 지정할 수도 있습니다.

```powershell
.\dist\HiddenFinder.exe "C:\Users"
```

## 검색 기준과 제한

- 파일 이름이 아니라 Windows `Hidden` 속성으로 판단합니다. 이름이 점으로 시작한다는 이유만으로 결과에 포함하지 않습니다.
- 선택한 폴더 자체는 제외합니다. 숨겨진 폴더 안에서도 각 항목 자체의 숨김 속성을 확인합니다.
- 시스템 파일도 숨김 속성이 있으면 표시합니다. 원본 파일의 내용이나 속성은 변경하지 않습니다.
- 접근할 수 없는 경로는 건너뛰고 상태 표시줄에 실패 횟수를 표시합니다. 관리자 권한은 자동 요청하지 않습니다.
- 순환과 중복 탐색을 방지하기 위해 폴더 링크와 정션은 따라가지 않습니다. 숨김 속성이 있는 링크 자체는 결과에 표시합니다.
- 크기는 파일의 논리적 크기입니다. 폴더와 링크의 크기는 계산하지 않습니다.
- 검색을 중지했거나 접근 실패가 있으면 부분 결과입니다. 느린 네트워크나 장치의 파일 시스템 호출 중에는 중지가 늦게 반영될 수 있습니다.
- 발견한 결과를 메모리에 보관하므로 항목 수가 매우 많으면 메모리 사용량이 증가합니다.

## 개발 및 검증

Windows와 .NET 8 SDK에서 실행합니다. 별도의 테스트 패키지 없이 실제 임시 파일과 WPF 화면을 검증합니다.

```powershell
# Release 빌드
dotnet build HiddenFinder/HiddenFinder.csproj -c Release

# 숨김 속성, 재귀 탐색, 취소, CSV 검증
dotnet run --project tests/ScannerChecks.csproj -c Release

# 실제 WPF 검색 결과, 필터, 요약, 최소 창 크기 검증
dotnet run --project tests-ui/UiChecks.csproj -c Release
```

| 경로 | 내용 |
| --- | --- |
| `HiddenFinder/` | WPF 화면과 검색 엔진 |
| `HiddenFinder/Assets/` | 앱 아이콘 PNG와 다중 해상도 ICO |
| `tests/` | 검색 엔진 검증 |
| `tests-ui/` | WPF 화면 검증 |
| `scripts/generate_icon.py` | 아이콘 생성 스크립트, Pillow 필요 |
| `docs/` | 실제 실행 화면 스크린샷 |

아이콘은 폴더와 돋보기를 조합한 자체 도형 디자인입니다. 16px부터 256px까지의 ICO 이미지를 실행 파일과 창 아이콘에 포함합니다. README 스크린샷은 문서용 샘플 파일을 실제로 검색한 화면입니다.
