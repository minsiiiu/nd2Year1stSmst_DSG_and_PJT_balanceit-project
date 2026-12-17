# BALANCIT

건양대학교 의료IT공학과 2학년 1학기 프로젝트. 음식 검색과 일일 섭취 기록을 한 화면에 모아 열량·영양소 합계를 확인하는 Windows 데스크톱 앱입니다. 솔루션과 프로젝트 이름에는 개발 당시 명칭인 `FoodIT_Project`가 남아 있습니다.

## 화면과 데이터 흐름

| 화면 | 동작 |
| --- | --- |
| Login / Register | 사용자 프로필 조회·등록, 입력값 확인, 신체·활동 정보로 기초대사량 및 목표 열량 계산 |
| MainWindow | 음식 카탈로그 조회, 선택한 음식의 일자별 기록 저장, 목표 대비 섭취량 표시 |
| Result / SeeMore | 일자별 합계와 개별 섭취 기록 조회 |

~~~mermaid
flowchart LR
    A["WPF 로그인·등록"] --> U["사용자 RTDB"]
    B["대시보드·상세 보기"] --> U
    B --> F["음식 카탈로그 RTDB"]
    U --> V["일자별 합계·LiveCharts"]
~~~

[솔루션](FoodIT_Project.sln)은 C#·WPF / .NET Framework 4.7.2를 사용합니다. [NuGet 목록](FoodIT_Project/packages.config)에 FireSharp, LiveCharts, Newtonsoft.Json 등 당시 버전이 기록되어 있습니다. 사용자 경로에는 프로필과 날짜별 `NutritionRecords`를 저장하고 음식 카탈로그는 별도 DB의 `foods`에서 읽습니다.

## 빌드 및 실행 조건

1. Windows에서 Visual Studio의 **.NET 데스크톱 개발** 워크로드와 .NET Framework 4.7.2 Developer Pack 또는 Targeting Pack을 준비합니다.
2. `FoodIT_Project/App.config.example`을 같은 폴더의 `App.config`로 복사합니다. 이 로컬 파일은 Git에서 제외됩니다.
3. 데모에 쓸 별도 환경에서 합성 계정·음식 데이터와 DB 설정을 준비합니다. 프로젝트에서 구성한 두 DB의 URL은 끝에 `/`를 포함합니다.
4. `FoodIT_Project.sln`을 연 뒤 NuGet 패키지를 복원하고 빌드합니다. 로그인 창이 시작 화면입니다.

소스의 로그인은 DB에 저장된 비밀번호 문자열을 비교합니다. Firebase Realtime Database의 레거시 DB secret을 데스크톱 클라이언트에서 사용하는 구조이므로 실제 서비스에 적용하기 전에 사용자별 인증과 DB 접근 규칙이 필요합니다. Windows 빌드와 Firebase 연동은 이번 정리에서 실행 검증하지 않았습니다.

[기말 발표 자료](docs/기말발표_v1.0.0.pptx) · [Firebase REST 인증 방식](https://firebase.google.com/docs/database/rest/auth)
