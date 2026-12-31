using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace TickTockTactics.Workshop;

public static class Storage
{
    private sealed record SaveFile(int Version, Company Company);
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public static void Save(string path, Company company)
    {
        var json = JsonSerializer.Serialize(new SaveFile(3, company), Options);
        Parse(json);
        Write(path, json);
    }

    private sealed record CampaignSave(int Version, Campaign Campaign);

    public static void SaveCampaign(string path, Campaign campaign)
    {
        campaign.Validate();
        Write(path, JsonSerializer.Serialize(new CampaignSave(2, campaign), Options));
    }

    public static Campaign LoadCampaign(string path)
    {
        var data = JsonSerializer.Deserialize<CampaignSave>(File.ReadAllText(path), Options);
        if (data is not { Version: 1 or 2, Campaign: { } campaign })
            throw new InvalidDataException("Unsupported campaign save.");
        campaign.Validate();
        return campaign;
    }

    private static void Write(string path, string json)
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, json);
        if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
        else File.Move(temp, path);
    }

    public static Company Load(string path) => Parse(File.ReadAllText(path));

    private static string Upgrade(JsonElement root)
    {
        // The prototype Herald had Aid and Rally as active spells. Retire their orders,
        // refund spent points, and keep all named presets and portable skills.
        var file = JsonNode.Parse(root.GetRawText())!;
        file["Version"] = 2;
        static bool Obsolete(JsonNode? id) => id?.GetValue<string>() is "aid" or "rally";
        static void UpgradeBuild(JsonNode build)
        {
            var supports = new JsonArray();
            if (build["Primary"]!.GetValue<string>() == "Herald")
            {
                build["Secondary"] = null;
                build["Actives"] = new JsonArray();
                build["Orders"] = new JsonArray();
                supports.Add("standard");
            }
            else
            {
                if (build["Secondary"]?.GetValue<string>() == "Herald") build["Secondary"] = null;
                var actives = build["Actives"]!.AsArray();
                foreach (var id in actives.Where(Obsolete).ToList()) actives.Remove(id);
                var orders = build["Orders"]!.AsArray();
                foreach (var rule in orders.Where(t => Obsolete(t!["Action"])).ToList()) orders.Remove(rule);
            }
            if (build["Support"] is { } single) supports.Add(single.GetValue<string>());
            build.AsObject().Remove("Support");
            build["Supports"] = supports;
        }
        foreach (var member in file["Company"]!["Members"]!.AsArray())
        {
            var learned = member!["Learned"]!.AsArray();
            foreach (var id in learned.Where(Obsolete).ToList()) learned.Remove(id);
            UpgradeBuild(member["Current"]!);
            foreach (var preset in member["Presets"]!.AsObject()) UpgradeBuild(preset.Value!);
        }
        return file.ToJsonString();
    }

    // Rename only job fields and point keys. A recruit or a preset may itself be called Rogue.
    private static string RenameRogue(string json)
    {
        var file = JsonNode.Parse(json)!;
        file["Version"] = 3;
        static void Rename(JsonNode build)
        {
            foreach (string field in new[] { "Primary", "Secondary" })
                if (build[field]?.GetValue<string>() == "Rogue") build[field] = "Thief";
        }
        foreach (var r in file["Company"]!["Members"]!.AsArray())
        {
            var points = r!["Points"]!.AsObject();
            if (points.TryGetPropertyValue("Rogue", out var amount))
            {
                points["Thief"] = amount!.GetValue<int>();
                points.Remove("Rogue");
            }
            Rename(r["Current"]!);
            foreach (var preset in r["Presets"]!.AsObject()) Rename(preset.Value!);
        }
        return file.ToJsonString();
    }

    // Drafts may have unmet prerequisites. Unknown IDs or malformed data are different:
    // reject the whole file rather than silently stripping parts of a saved character.
    public static Company Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("Version", out var version) ||
            !version.TryGetInt32(out var value) || value is not (1 or 2 or 3))
            throw new InvalidDataException("Unsupported workshop save.");
        if (value == 1) json = Upgrade(document.RootElement);
        if (value < 3) json = RenameRogue(json);
        var file = JsonSerializer.Deserialize<SaveFile>(json, Options);
        if (file is not { Version: 3, Company: { } company } || company.Members.IsDefault ||
            company.Members.Length != 4) throw new InvalidDataException("Unsupported workshop save.");
        ValidateRoster(company, Company.Start());
        return company;
    }

    internal static void ValidateRoster(Company company, Company template)
    {
        var expected = template.Members.Select(m => m.Id);
        if (!expected.SequenceEqual(company.Members.Select(m => m.Id)))
            throw new InvalidDataException("Invalid roster IDs.");
        HashSet<Cell> occupied = [];
        foreach (var r in company.Members)
        {
            if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Length > 12 ||
                r.Position is Cell c && (c.Lane is < 0 or > 2 || !occupied.Add(c)) ||
                r.Aptitude.Hp is < -10 or > 10 || r.Aptitude.Speed is < -5 or > 5 ||
                r.Learned.Distinct().Count() != r.Learned.Length || r.Learned.Any(id => Catalog.Skill(id).Cost == 0) ||
                Enum.GetValues<Job>().Any(j => r.Remaining(j) < 0))
                throw new InvalidDataException("Invalid recruit data.");
            _ = Catalog.Trait(r.Aptitude.Trait);
            foreach (var b in r.Presets.Values.Append(r.Current))
            {
                if (!b.Slots.IsDefault && (b.Slots.Length != 4 || !b.Slots.Contains(null) ||
                    !b.Slots.OfType<string>().Order().SequenceEqual(b.Actives.Order())))
                    throw new InvalidDataException("Invalid rotation.");
                if (b.Actives.Length > 3 || b.Orders.Length > 6 ||
                    b.Actives.Any(id => Catalog.Skill(id).Slot != Slot.Active) ||
                    b.Orders.Any(t => Catalog.Skill(t.Action).Slot != Slot.Active) ||
                    b.Supports.IsDefault || b.Supports.Length > b.SupportLimit ||
                    b.Supports.Any(id => Catalog.Skill(id).Slot != Slot.Support) ||
                    b.Reaction != null && Catalog.Skill(b.Reaction).Slot != Slot.Reaction)
                    throw new InvalidDataException("Invalid ability slots.");
            }
        }
    }
}
