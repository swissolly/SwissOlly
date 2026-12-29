using SwissOlly.Core.Models;

namespace SwissOlly.Tests;

public class PanelTitleTextTests
{
    [Theory]
    [InlineData("Network Intel[R] I211 Gigabit Network Connection  2", "Network Intel I211 Gigabit #2")]
    [InlineData("Network Intel[R] Wireless-AC 9260 160MHz  2", "Network Intel Wireless-AC 9260 160MHz #2")]
    [InlineData("Network Intel(R) Ethernet Controller I225-V", "Network Intel Ethernet Controller I225-V")]
    [InlineData("Network Realtek PCIe GbE Family Controller", "Network Realtek PCIe GbE Family Controller")]
    [InlineData("Network Killer(TM) Wi-Fi 6E AX1675x 160MHz Wireless Network Adapter", "Network Killer Wi-Fi 6E AX1675x 160MHz Wireless")]
    [InlineData("Network Ethernet", "Network Ethernet")]
    [InlineData("Network Wi-Fi _3", "Network Wi-Fi #3")]
    public void Network_Titles_Read_Like_Adapter_Names(string stored, string shown)
    {
        Assert.Equal(shown, PanelTitleText.ForDisplay("net-x", stored));
    }

    [Fact]
    public void A_Title_That_Is_Only_Network_Connection_Keeps_It()
    {
        Assert.Equal("Network Network Connection", PanelTitleText.ForDisplay("net-x", "Network Network Connection"));
    }

    [Theory]
    [InlineData("cpu-total", "CPU Total")]
    [InlineData("disk-c", "Disk C:\\")]
    [InlineData("gpu-0", "GPU Usage  2")]
    public void Other_Panels_Are_Left_Alone(string key, string title)
    {
        Assert.Equal(title, PanelTitleText.ForDisplay(key, title));
    }
}
