// CERTEXAM_PBQ_GRADING_PHASE2
using System;
using System.Linq;

namespace CertExamStudio_V2._0
{
    // Read-only operational predicates. NEVER parse console output and never mutate running state.
    internal static class PbqOperationalGrader
    {
        internal static bool Evaluate(PbqGradingRule rule, NetworkTopologyData topology, TopologyDevice source,
            out string observed)
        {
            observed="<missing>";
            string expected=(rule.Expected??"").Trim();
            if(rule.Property=="OspfNeighborFull" || rule.Property=="EigrpNeighbor" || rule.Property=="BgpNeighbor")
            {
                var peer=topology.Devices.FirstOrDefault(d=>
                    string.Equals(d.Id,expected,StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(d.Name,expected,StringComparison.OrdinalIgnoreCase));
                if(peer==null) {observed="Peer not found";return false;}
                if(rule.Property=="BgpNeighbor")
                {
                    bool established=BgpRoutingR82.Peers(source,topology).Any(p=>p.peer.Id==peer.Id);
                    observed=established?"Established (simulated)":"Idle / absent";
                    return established;
                }
                if(rule.Property=="OspfNeighborFull")
                {
                    bool connected=TopologyOspfRouting.Nearest(source,topology,null)
                        .Any(p=>p.Peer.Id==peer.Id);
                    // A peer-level rule passes when at least one actual adjacency
                    // is FULL on both ends, including parallel physical links.
                    bool full=TopologyOspfRouting.Nearest(source,topology,null,requireFull:true)
                        .Any(p=>p.Peer.Id==peer.Id);
                    observed=full?"FULL (simulated)":connected?"Not FULL":"No matching adjacency";
                    return full;
                }
                bool neighbor=TopologyEigrpRouting.Neighbors(source,topology)
                    .Any(n=>n.Peer.Id==peer.Id);
                observed=neighbor?"UP (simulated)":"DOWN / absent";
                return neighbor;
            }
            if(rule.Property=="InstalledRoute")
            {
                // Interface field identifies canonical prefix, e.g. 4.4.4.4/32.
                return TopologyStaticRouting.MatchInstalledRoute(source,topology,
                    rule.Interface??"",expected,out observed);
            }
            if(rule.Property=="Reachable")
            {
                bool reached=TopologyStaticRouting.CanPing(source,topology,expected);
                observed=reached?"Reachable":"Unreachable";
                return reached;
            }
            observed="Unsupported operational rule";
            return false;
        }
    }
}
