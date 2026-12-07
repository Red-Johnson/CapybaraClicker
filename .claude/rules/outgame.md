---
paths:
  - "Assets/01_Script/Outgame/**"
  - "Assets/01_Script/UI/**"
---

## 참조 방향

- Presentation은 UseCase를 거치는 것이 기본이다.
- 예외로 입력 칸의 안내문은 Presentation이 Domain의 명세에 바로 묻고 그 `ErrorMessage`를 보여 준다. 버튼을 켜고 끄는 일은 그대로 UseCase의 `CanExecute`로 정한다.
