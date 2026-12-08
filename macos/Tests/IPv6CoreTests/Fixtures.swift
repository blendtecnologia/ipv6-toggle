// SPDX-License-Identifier: GPL-2.0-or-later
// Saídas de exemplo do networksetup (formato do macOS 13–15).
enum Fixtures {
    static let listAll = """
    An asterisk (*) denotes that a network service is disabled.
    Wi-Fi
    USB 10/100/1000 LAN
    *Thunderbolt Bridge
    Fortinet VPN
    """

    static let order = """
    An asterisk (*) denotes that a network service is disabled.
    (1) USB 10/100/1000 LAN
    (Hardware Port: USB 10/100/1000 LAN, Device: en5)

    (2) Wi-Fi
    (Hardware Port: Wi-Fi, Device: en0)

    (3) Fortinet VPN
    (Hardware Port: Fortinet VPN, Device: )

    (*) Thunderbolt Bridge
    (Hardware Port: Thunderbolt Bridge, Device: bridge0)

    (4) Ethernet, Dock
    (Hardware Port: Ethernet, Dock, Device: en7)

    """

    static let infoAutomatic = """
    DHCP Configuration
    IP address: 192.168.0.23
    Subnet mask: 255.255.255.0
    Router: 192.168.0.1
    Client ID:
    IPv6: Automatic
    IPv6 IP address: 2804:1e68:c219:dc31:1c2a::1
    IPv6 Router: fe80::1
    Wi-Fi ID: 3c:22:fb:00:11:22
    """

    static let infoOff = """
    DHCP Configuration
    IP address: 10.0.0.5
    Subnet mask: 255.255.255.0
    Router: 10.0.0.1
    Client ID:
    IPv6: Off
    Ethernet Address: aa:bb:cc:dd:ee:ff
    """

    static let infoManual = """
    Manual Configuration
    IP address: 10.0.0.9
    Subnet mask: 255.255.255.0
    Router: 10.0.0.1
    IPv6: Manual
    IPv6 IP address: 2001:db8::2
    IPv6 Prefix Length: 64
    IPv6 Router: 2001:db8::1
    """

    static let infoLinkLocal = """
    DHCP Configuration
    IP address: 10.0.0.5
    IPv6: Link-local
    """

    // Só tem "IPv6 IP address": a chave "IPv6" não aparece → desconhecido.
    static let infoNoIPv6Line = """
    DHCP Configuration
    IPv6 IP address: none
    """
}
