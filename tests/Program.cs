using VpnKillSwitch;
using static VpnKillSwitch.TunnelSignals;

static void Expect(bool condition, string description)
{
    if (!condition) throw new Exception(description);
}
var direct = new EgressInfo("192.0.2.1", "US", "AS64500");
var sameNetwork = new EgressInfo("192.0.2.2", "US", "AS64500");
var tunnel = new EgressInfo("198.51.100.1", "DE", "AS64501");
var incomplete = new EgressInfo("198.51.100.1", null, null);
Expect(EvaluateEgress(null, direct, ["DE", "FR"]).State == SignalState.Down, "No tunnel must block");
Expect(EvaluateEgress(tunnel, null, ["DE", "FR"]).State == SignalState.Unknown, "Direct timeout must not be healthy");
Expect(EvaluateEgress(direct, direct, null).State == SignalState.Down, "Same IP must block");
Expect(EvaluateEgress(sameNetwork, direct, null).State == SignalState.Down, "Same ASN must block");
Expect(EvaluateEgress(incomplete, direct, null).State == SignalState.Unknown, "Missing ASN must block");
Expect(EvaluateEgress(incomplete, direct, ["DE", "FR"]).State == SignalState.Unknown, "Missing country must block");
Expect(EvaluateEgress(tunnel with { CountryCode = "US" }, direct, ["DE", "FR"]).State == SignalState.Down, "Unexpected country must block");
Expect(EvaluateEgress(tunnel, direct, ["de", "FR"]).State == SignalState.Healthy, "Verified country and different ASN");
Expect(EvaluateEgress(tunnel with { CountryCode = "FR" }, direct, ["DE", "FR"]).State == SignalState.Healthy, "Second allowed country passes");
Expect(EvaluateEgress(tunnel, direct, []).State == SignalState.Healthy, "Empty country list does not impose a country restriction");
Expect(EgressInfo.Parse("{\"ip\":\"198.51.100.1\",\"country\":\"DE\",\"org\":\"AS64501 Example\"}")?.CountryCode == "DE", "ipinfo country key");
Expect(EgressInfo.Parse("{\"ip\":\"not-an-ip\"}") is null, "Reject malformed IP");
long last = -1;
int count = RecoveryEvidence.Advance(0, true, 1, ref last);
count = RecoveryEvidence.Advance(count, true, 1, ref last);
count = RecoveryEvidence.Advance(count, true, 1, ref last);
Expect(count == 1, "Cached sample cannot count three times");
count = RecoveryEvidence.Advance(count, true, 2, ref last);
count = RecoveryEvidence.Advance(count, true, 3, ref last);
Expect(count == 3, "Three new samples count as three");
Expect(RecoveryEvidence.Advance(0, false, 3, ref last) == 1, "No egress configured: other signal may count");
Expect(EgressInfo.Parse("{\"ip\":\"198.51.100.1\",\"country_code\":\"DE\",\"connection\":{\"asn\":64501}}")?.Network == "AS64501", "Nested numeric ASN from ipwho.is");
Expect(IsSyntheticIpv4(System.Net.IPAddress.Parse("198.18.0.4")), "Synthetic TUN DNS detected");
Expect(IsSyntheticIpv4(System.Net.IPAddress.Parse("198.19.255.254")), "Synthetic range covers both subnets");
Expect(!IsSyntheticIpv4(System.Net.IPAddress.Parse("104.26.13.205")), "Real IPv4 not classified as synthetic");
Expect(ParsePublicDnsAnswer("{\"Status\":0,\"Answer\":[{\"type\":1,\"data\":\"198.18.0.4\"},{\"type\":1,\"data\":\"104.26.13.205\"}]}")?.ToString() == "104.26.13.205", "Ignore synthetic answer");
Expect(ParsePublicDnsAnswer("{\"Status\":0,\"Answer\":[{\"type\":1,\"data\":\"192.168.0.1\"}]}") is null, "Reject private DoH result");
Expect(ParsePublicDnsAnswer("{\"Status\":3}") is null, "NXDOMAIN stays unverified");
Console.WriteLine("22 regression assertions passed.");
