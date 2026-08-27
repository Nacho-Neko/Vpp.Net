using Vpp.Net.BinApi.Handwritten;
using Vpp.Net.Core;

namespace Vpp.Net.Tests;

public sealed class VppApiHelperTests
{
    [Fact]
    public void IndexInterface_maps_display_name_and_tag()
    {
        var map = new Dictionary<string, uint>(StringComparer.Ordinal);
        VppApiHelper.IndexInterface(map, new SwInterfaceDetails
        {
            SwIfIndex = 7,
            InterfaceName = "VirtualEthernet0/0/1",
            Tag = "vhost-user-ins-abc",
        });

        Assert.Equal(7u, map["VirtualEthernet0/0/1"]);
        Assert.Equal(7u, map["vhost-user-ins-abc"]);
    }
}
