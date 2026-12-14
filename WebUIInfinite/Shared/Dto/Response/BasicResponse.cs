namespace WebUIInfinite.Shared.Dto.Response;

public class BasicResponse
{
    public bool Success { get; set; }

    /// <summary>可选的错误标识（由服务端返回，客户端映射成本地化文案）。</summary>
    public string? Message { get; set; }
}
