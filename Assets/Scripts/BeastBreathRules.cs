// Fixed Hold Breath durations, in six-second rounds. These traits do not grant underwater breathing.
public static class BeastBreathRules
{
    public static int? FixedRounds(string form)=>form=="Crocodile"?(int?)600:form=="Hippopotamus"?(int?)100:null;
}
