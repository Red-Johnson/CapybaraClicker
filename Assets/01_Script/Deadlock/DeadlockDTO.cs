using System.Collections.Generic;
using Newtonsoft.Json;

// Deadlock 에셋 API의 영웅 한 명. 도감에 쓰는 필드만 받는다
public class HeroDTO
{
    [JsonProperty("id")] public int Id { get; set; }
    [JsonProperty("name")] public string Name { get; set; }
    [JsonProperty("description")] public HeroDescriptionDTO Description { get; set; }
    [JsonProperty("tags")] public List<string> Tags { get; set; }
    [JsonProperty("hero_type")] public string HeroType { get; set; }
    [JsonProperty("gun_tag")] public string GunTag { get; set; }
    [JsonProperty("complexity")] public int Complexity { get; set; }
    [JsonProperty("images")] public HeroImagesDTO Images { get; set; }
    [JsonProperty("colors")] public HeroColorsDTO Colors { get; set; }
}

// 영웅 소개 글 (배경 이야기, 역할, 플레이 방식)
public class HeroDescriptionDTO
{
    [JsonProperty("lore")] public string Lore { get; set; }
    [JsonProperty("role")] public string Role { get; set; }
    [JsonProperty("playstyle")] public string Playstyle { get; set; }
}

// 영웅 이미지 주소 (webp는 Unity가 읽지 못해 png만 받는다)
public class HeroImagesDTO
{
    [JsonProperty("icon_hero_card")] public string IconHeroCard { get; set; }
    [JsonProperty("icon_image_small")] public string IconImageSmall { get; set; }
}

// 영웅 대표색
public class HeroColorsDTO
{
    [JsonProperty("style_hex")] public string StyleHex { get; set; }
}

// Deadlock 에셋 API의 아이템 한 개. 도감에 쓰는 필드만 받는다
public class ItemDTO
{
    [JsonProperty("id")] public long Id { get; set; }
    [JsonProperty("type")] public string Type { get; set; }
    [JsonProperty("name")] public string Name { get; set; }
    [JsonProperty("item_slot_type")] public string ItemSlotType { get; set; }
    [JsonProperty("item_tier")] public int ItemTier { get; set; }
    [JsonProperty("cost")] public int Cost { get; set; }
    [JsonProperty("shopable")] public bool Shopable { get; set; }
    [JsonProperty("image")] public string Image { get; set; }
    [JsonProperty("shop_image")] public string ShopImage { get; set; }
    [JsonProperty("description")] public ItemDescriptionDTO Description { get; set; }
    [JsonProperty("properties")] public Dictionary<string, ItemPropertyDTO> Properties { get; set; }
}

// 아이템 설명. 비어 있는 항목이 많다
public class ItemDescriptionDTO
{
    [JsonProperty("desc")] public string Desc { get; set; }
    [JsonProperty("desc2")] public string Desc2 { get; set; }
    [JsonProperty("active")] public string Active { get; set; }
    [JsonProperty("passive")] public string Passive { get; set; }
}

// 아이템 수치 한 줄 (쿨다운 30초 같은 값)
public class ItemPropertyDTO
{
    [JsonProperty("value")] public string Value { get; set; }
    [JsonProperty("label")] public string Label { get; set; }
    [JsonProperty("prefix")] public string Prefix { get; set; }
    [JsonProperty("postfix")] public string Postfix { get; set; }
}
