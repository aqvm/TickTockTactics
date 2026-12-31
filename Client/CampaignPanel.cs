using Godot;
using TickTockTactics;
using TickTockTactics.Workshop;

public partial class Practice
{
    private Campaign? campaign;
    private CampaignTrip? trip;
    private bool onMap;
    private (Company Team, int Member, int Page, Job School, int Preset) workshop;
    private string CampaignPath => ProjectSettings.GlobalizePath(testing ? "user://campaign-smoke.json" : "user://campaign.json");
    private string saveProblem = "";

    private void OpenCampaign()
    {
        try
        {
            campaign = System.IO.File.Exists(CampaignPath) ? Storage.LoadCampaign(CampaignPath) : Campaign.Start();
        }
        catch (Exception)
        {
            message = "Could not read campaign.json. No changes made. Check campaign.json.bak.";
            return;
        }
        workshop = (company, member, page, school, preset);
        company = campaign.Roster;
        SelectMember(0);
        page = 3;
        onMap = true;
        ClearField();
        if (!System.IO.File.Exists(CampaignPath)) SaveProgress();
    }

    private bool SaveProgress()
    {
        try
        {
            Storage.SaveCampaign(CampaignPath, campaign!);
            saveProblem = "";
            return true;
        }
        catch (Exception e)
        {
            GD.PrintErr(e.Message);
            saveProblem = "Campaign save failed. Check disk access and retry before leaving.";
            return false;
        }
    }

    private void ToMap()
    {
        campaign = campaign! with { Roster = company };
        SaveProgress();
        message = "";
        onMap = true;
        ClearField();
    }

    private void ExitCampaign()
    {
        if (saveProblem != "" && !SaveProgress()) return;
        (company, member, page, school, preset) = workshop;
        campaign = null;
        onMap = false;
        message = "Campaign saved separately. Workshop restored.";
        ClearField();
    }

    private void Travel(Contract contract)
    {
        if (saveProblem != "" && !SaveProgress()) return;
        try { trip = campaign!.Depart(contract); }
        catch (InvalidOperationException e) { message = e.Message; return; }
        onMap = false;
        StartRun(trip.Run);
    }

    private void CampaignMap()
    {
        Text(48, 45, "C A M P A I G N     /     C O M P A N Y   H A L L", 15, Gold);
        Text(48, 107, "Choose an expedition", 45, Ivory, true);
        Button(927, 50, 207, "Back to workshop", ExitCampaign);
        Button(1146, 50, 246, "Manage roster", () => { onMap = false; ClearField(); }, true);
        Text(48, 155, "Each wave you win earns 1 JP in each deployed recruit’s primary job, up to mastery. Keep earned points even after defeat.", 18, Mint);
        int i = 0;
        foreach (var contract in Contracts.All)
        {
            var route = contract.Route;
            bool cleared = campaign!.Cleared(contract);
            int x = 48 + 452*i++;
            Box(new(x, 197, 440, 268), Panel, cleared ? Mint : Rim);
            Text(x+24, 237, $"{route.Waves.Length} WAVES     /     " + (cleared ? "CLEARED" : contract == Contracts.Foundry ? "CHALLENGING" : contract == Contracts.Sands ? "SUGGESTED START" : "OPEN"), 15, cleared ? Mint : Gold);
            Text(x+24, 280, route.Name, 31, Ivory, true);
            Text(x+24, 315, contract.Brief, 16, Muted);
            string prize = contract.Reward is Job job ? cleared ? $"{job} unlocked" : $"Unlocks {job}" :
                cleared ? "Garden cleared    /    Training available" : "Poison challenge    /    Job points only";
            Text(x+24, 354, prize, 17, Gold);
            Button(x+24, 390, 180, "Field journal", () => OpenJournal(contract));
            Button(x+216, 390, 200, cleared ? "Run again" : "Set out", () => Travel(contract), !cleared);
        }
        Text(48, 521, "Company roster", 30, Ivory, true);
        Text(315, 520, "Select someone to train or deploy. Choose two to four recruits before setting out.", 17, Muted);
        for (int n = 0; n < company.Members.Length; n++)
        {
            int index = n;
            var r = company.Members[n];
            int x = 48 + n%3*452, y = 552 + n/3*108;
            var rect = new Rect2(x,y,440,96);
            bool deployed = r.Position != null;
            Box(rect, deployed ? Slate : Panel, rect.HasPoint(mouse) ? Gold : Rim);
            Text(x+18,y+37,r.Name,23,Ivory,true);
            Text(x+297,y+36,PlaceLabel(r),16,deployed ? Mint : Muted);
            Text(x+18,y+73,$"{r.Current.Primary}    /    {r.Remaining(r.Current.Primary)} JP free    /    {r.Points.Values.Sum()} JP earned",16,Muted);
            buttons.Add((rect, () => { SelectMember(index); page = 1; onMap = false; ClearField(); }, null));
        }
        Text(48, 816, saveProblem != "" ? saveProblem : message != "" ? message :
            "Progress saves here and after every campaign fight. Leaving an expedition ends the attempt.",
            17, saveProblem != "" ? Red : message != "" ? Gold : Muted);
        if (Contracts.All.All(campaign!.Cleared))
            Text(48, 863, "All three expeditions cleared. Every job is available to the company.", 18, Gold);
        if (saveProblem != "") Button(1170, 792, 222, "Retry save", () => SaveProgress());
    }

    private string Rewards()
    {
        if (trip == null) return "Workshop trial, no rewards";
        var gains = campaign!.Roster.Members.Where(r => r.Position != null).Select(r =>
            $"{r.Name} +{r.Points.Values.Sum()-home.Company.Members.Single(m => m.Id == r.Id).Points.Values.Sum()} JP");
        return string.Join("    /    ", gains) + (trip.Unlocked ? $"     •     {trip.Contract.Reward} unlocked!" : "");
    }
}
