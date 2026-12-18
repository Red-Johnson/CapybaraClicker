using Newtonsoft.Json;

// 업그레이드 스펙 한 줄. Supabase upgrade_specs 테이블의 컬럼 이름(JSON 키)과 맞춘다.
public class UpgradeSpecDTO
{
    public string type;
    public string name;

    [JsonProperty("description_format")]
    public string descriptionFormat;

    [JsonProperty("cost_currency")]
    public string costCurrency;

    [JsonProperty("base_cost")]
    public double baseCost;

    [JsonProperty("cost_growth_rate")]
    public double costGrowthRate;

    [JsonProperty("effect_per_level")]
    public double effectPerLevel;

    [JsonProperty("max_level")]
    public int maxLevel;
}
