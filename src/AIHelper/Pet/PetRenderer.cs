using AIHelper.Common;

namespace AIHelper.Pet;

/// <summary>宠物表情。</summary>
public enum PetExpression { Normal, Angry, Scared }

/// <summary>
/// 桌宠渲染/素材：类型 → 英文文件名映射（对标 Clack Clack 官方 8 只猫阵容）。
/// 素材命名：{prefix}_{normal|angry|scared}.png，存放于 config\pet_img\。
/// </summary>
public static class PetRenderer
{
    // 中文类型 → 英文前缀（8 只猫，对齐 Clack Clack 官方名单）
    private static readonly Dictionary<string, string> TypeToPrefix = new()
    {
        { "黑猫",   "black" },
        { "暹罗猫", "siamese" },
        { "黄粽子", "orange_tabby" },
        { "旺财",   "wangcai" },
        { "奶牛猫", "cow" },
        { "布偶猫", "ragdoll" },
        { "豹猫",   "bengal" },
        { "狸花猫", "tabby" },
    };

    public static string[] AllTypes => TypeToPrefix.Keys.ToArray();

    public static string GetFilePrefix(string type)
    {
        if (TypeToPrefix.TryGetValue(type, out var p)) return p;
        return "black";
    }

    public static string GetExprSuffix(PetExpression expr) => expr switch
    {
        PetExpression.Angry => "angry",
        PetExpression.Scared => "scared",
        _ => "normal"
    };

    /// <summary>返回素材路径（存在才返回），否则 null（调用方走矢量兜底）。</summary>
    public static string? GetImagePath(string type, PetExpression expr)
    {
        var prefix = GetFilePrefix(type);
        var suffix = GetExprSuffix(expr);
        var path = Path.Combine(AppPaths.PetImgDir, $"{prefix}_{suffix}.png");
        return File.Exists(path) ? path : null;
    }
}
