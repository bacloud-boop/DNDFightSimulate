public static class BeastLeapRules
{
    // Planar Standing Leap only. Vertical jumps and ordinary running-start jumping remain deferred.
    public static int Distance(string form)=>form=="Frog"?10:form=="Giant Frog"||form=="Giant Toad"?20:0;
}
