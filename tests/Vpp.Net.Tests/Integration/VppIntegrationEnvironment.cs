namespace Vpp.Net.Tests.Integration;

/// <summary>本地 VPP 集成测试门禁(/run/vpp/api.sock 存在且 VPP_INTEGRATION!=0).</summary>
public static class VppIntegrationEnvironment
{
    public const string ApiSocketPath = "/run/vpp/api.sock";
    public const string StatsSocketPath = "/run/vpp/stats.sock";

    public static bool IsAvailable =>
        !string.Equals(Environment.GetEnvironmentVariable("VPP_INTEGRATION"), "0", StringComparison.Ordinal)
        && File.Exists(ApiSocketPath)
        && File.Exists(StatsSocketPath);
}

/// <summary>跳过未安装/未启动 VPP 的环境.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class VppLiveFactAttribute : FactAttribute
{
    public VppLiveFactAttribute()
    {
        if (!VppIntegrationEnvironment.IsAvailable)
            Skip = "VPP live test skipped: set VPP_INTEGRATION=1 and start vpp.service with api/stats sockets";
    }
}

[CollectionDefinition("VppLive", DisableParallelization = true)]
public sealed class VppLiveCollectionDefinition;
