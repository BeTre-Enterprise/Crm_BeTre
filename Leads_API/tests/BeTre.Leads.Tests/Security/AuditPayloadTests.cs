using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Common.Observability;

namespace BeTre.Leads.Tests.Security;

public sealed class AuditPayloadTests
{
    private static JsonElement Parse(string? json) =>
        JsonDocument.Parse(json ?? "null").RootElement.Clone();

    [Fact]
    public void Redacts_a_secret_by_field_name()
    {
        var json = AuditPayload.Serialize(new { name = "Empresa", accessToken = "eyJhbGciOi" });

        var payload = Parse(json);
        Assert.Equal("Empresa", payload.GetProperty("name").GetString());
        Assert.Equal(SensitiveData.Placeholder, payload.GetProperty("accessToken").GetString());
    }

    [Fact]
    public void Keeps_personal_data_because_it_is_what_is_being_audited()
    {

        var json = AuditPayload.Serialize(new { email = "contato@example.com" });

        Assert.Equal("contato@example.com", Parse(json).GetProperty("email").GetString());
    }

    [Fact]
    public void Redacts_inside_nested_objects_and_arrays()
    {

        var json = AuditPayload.Serialize(new
        {
            user = new { name = "Ana", passwordHash = "$2a$12$abc" },
            integrations = new[] { new { provider = "smtp", clientSecret = "s3cr3t" } }
        });

        var payload = Parse(json);
        Assert.Equal("Ana", payload.GetProperty("user").GetProperty("name").GetString());
        Assert.Equal(
            SensitiveData.Placeholder,
            payload.GetProperty("user").GetProperty("passwordHash").GetString());
        Assert.Equal(
            SensitiveData.Placeholder,
            payload.GetProperty("integrations")[0].GetProperty("clientSecret").GetString());
    }

    [Fact]
    public void Redacts_a_payload_that_arrives_already_serialized()
    {

        var json = AuditPayload.Serialize("""{"refreshToken":"abc","page":2}""");

        var payload = Parse(json);
        Assert.Equal(SensitiveData.Placeholder, payload.GetProperty("refreshToken").GetString());
        Assert.Equal(2, payload.GetProperty("page").GetInt32());
    }

    [Fact]
    public void Truncates_a_field_that_does_not_belong_in_audit()
    {

        var body = new string('x', AuditPayload.MaxFieldLength + 500);

        var stored = Parse(AuditPayload.Serialize(new { body })).GetProperty("body").GetString()!;

        Assert.EndsWith(AuditPayload.TruncationSuffix, stored, StringComparison.Ordinal);
        Assert.Equal(AuditPayload.MaxFieldLength + AuditPayload.TruncationSuffix.Length, stored.Length);
    }

    [Fact]
    public void Keeps_a_field_that_fits()
    {
        var text = new string('x', AuditPayload.MaxFieldLength);

        Assert.Equal(text, Parse(AuditPayload.Serialize(new { text })).GetProperty("text").GetString());
    }

    [Fact]
    public void Null_stays_null()
    {
        Assert.Null(AuditPayload.Serialize(null));
    }

    [Fact]
    public void Diff_keeps_only_the_fields_that_changed()
    {

        var before = new { id = 1, title = "Projeto A", ownerUserId = "u1", expectedValue = 1000 };
        var after = new { id = 1, title = "Projeto A", ownerUserId = "u2", expectedValue = 1000 };

        var (storedBefore, storedAfter) = AuditPayload.Diff(before, after);

        var beforePayload = Parse(storedBefore);
        var afterPayload = Parse(storedAfter);

        Assert.Equal("u1", beforePayload.GetProperty("ownerUserId").GetString());
        Assert.Equal("u2", afterPayload.GetProperty("ownerUserId").GetString());
        Assert.False(beforePayload.TryGetProperty("title", out _));
        Assert.False(afterPayload.TryGetProperty("expectedValue", out _));
    }

    [Fact]
    public void Diff_of_an_update_that_changed_nothing_stores_nothing()
    {

        var unchanged = new { id = 1, title = "Projeto A" };

        var (before, after) = AuditPayload.Diff(unchanged, unchanged);

        Assert.Null(before);
        Assert.Null(after);
    }

    [Fact]
    public void Diff_records_a_field_that_appeared_or_disappeared()
    {
        var (before, after) = AuditPayload.Diff(new { id = 1 }, new { id = 1, ownerUserId = "u1" });

        Assert.Equal(JsonValueKind.Null, Parse(before).GetProperty("ownerUserId").ValueKind);
        Assert.Equal("u1", Parse(after).GetProperty("ownerUserId").GetString());
    }

    [Fact]
    public void Diff_on_creation_keeps_the_whole_record()
    {

        var (before, after) = AuditPayload.Diff(null, new { id = 1, title = "Projeto A" });

        Assert.Null(before);
        Assert.Equal("Projeto A", Parse(after).GetProperty("title").GetString());
    }

    [Fact]
    public void Diff_still_redacts()
    {
        var (before, after) = AuditPayload.Diff(
            new { apiKey = "antigo" },
            new { apiKey = "novo" });

        Assert.Equal(SensitiveData.Placeholder, Parse(before).GetProperty("apiKey").GetString());
        Assert.Equal(SensitiveData.Placeholder, Parse(after).GetProperty("apiKey").GetString());
    }
}

public sealed class AuditActionPolicyTests
{
    [Theory]
    [InlineData(AuditActions.Login)]
    [InlineData(AuditActions.LoginBlocked)]
    [InlineData(AuditActions.UserResetPassword)]
    [InlineData(AuditActions.LgpdAnonymize)]
    [InlineData(AuditActions.LeadSensitiveRead)]
    [InlineData(AuditActions.CompanyMerge)]
    public void Security_relevant_actions_record_where_the_request_came_from(string action)
    {
        Assert.True(AuditActionPolicy.RecordsRequestOrigin(action));
    }

    [Theory]
    [InlineData(AuditActions.CompanyCreate)]
    [InlineData(AuditActions.OpportunityUpdate)]
    [InlineData(AuditActions.ActivityComplete)]
    [InlineData(AuditActions.NoteCreate)]
    [InlineData(AuditActions.EstimateApprove)]
    public void Routine_commercial_actions_do_not_record_origin(string action)
    {
        Assert.False(AuditActionPolicy.RecordsRequestOrigin(action));
    }

    [Fact]
    public void Every_action_in_the_policy_still_exists()
    {

        var declared = typeof(AuditActions)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToHashSet(StringComparer.Ordinal);

        var orphans = AuditActionPolicy.ActionsRecordingOrigin
            .Where(action => !declared.Contains(action))
            .ToList();

        Assert.True(orphans.Count == 0, $"Acoes orfas na politica de origem: {string.Join(", ", orphans)}");
    }

    [Fact]
    public void Action_names_are_unique()
    {
        var declared = typeof(AuditActions)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();

        Assert.Equal(declared.Count, declared.Distinct(StringComparer.Ordinal).Count());
    }
}
