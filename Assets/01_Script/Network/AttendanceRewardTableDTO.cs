using System.Collections.Generic;
using System;


// 출석 보상 하나. 필드 이름을 JSON 키와 같게 짓는다.
[Serializable]
public class AttendanceRewardDTO
{
    public int day;
    public string type;
    public int amount;
}

// 출석 보상 테이블 전체. 서버가 rewards라는 이름으로 보낸 목록이 담긴다.
[Serializable]
public class AttendanceRewardTableDTO
{
    public List<AttendanceRewardDTO> rewards;
}
