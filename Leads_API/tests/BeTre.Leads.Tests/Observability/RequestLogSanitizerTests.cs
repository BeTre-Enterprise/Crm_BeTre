using BeTre.Leads.Application.Common.Observability;
using BeTre.Leads.Web.Common;
using Microsoft.AspNetCore.Http;

namespace BeTre.Leads.Tests.Observability;

public sealed class RequestLogSanitizerTests
{
    [Theory]
    [InlineData("d290f1ee-6c54-4b01-90e6-d701748f0851")]
    [InlineData("web-01.session:42")]
    [InlineData("A_b-C.1")]
    public void Accepts_a_correlation_id_that_is_safe_to_write_in_a_log(string value)
    {
        Assert.True(RequestLogSanitizer.IsAcceptableRequestId(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]

    [InlineData("ok\nFATAL algo terrivel aconteceu")]
    [InlineData("ok\r\nFATAL")]
    [InlineData("id com espaco")]
    [InlineData("<script>alert(1)</script>")]
    public void Rejects_a_correlation_id_that_is_not_safe(string? value)
    {
        Assert.False(RequestLogSanitizer.IsAcceptableRequestId(value));
    }

    [Fact]
    public void Rejects_a_correlation_id_that_would_bloat_every_log_line()
    {
        var oversized = new string('a', RequestLogSanitizer.MaxRequestIdLength + 1);

        Assert.False(RequestLogSanitizer.IsAcceptableRequestId(oversized));
        Assert.True(RequestLogSanitizer.IsAcceptableRequestId(oversized[..RequestLogSanitizer.MaxRequestIdLength]));
    }

    [Fact]
    public void Keeps_a_path_without_query_untouched()
    {
        var sanitized = RequestLogSanitizer.SanitizePath(new PathString("/api/v1/companies"), new QueryString());

        Assert.Equal("/api/v1/companies", sanitized);
    }

    [Fact]
    public void Keeps_harmless_query_values()
    {

        var sanitized = RequestLogSanitizer.SanitizePath(
            new PathString("/api/v1/companies"),
            new QueryString("?page=2&pageSize=50&query=betre"));

        Assert.Equal("/api/v1/companies?page=2&pageSize=50&query=betre", sanitized);
    }

    [Fact]
    public void Redacts_the_password_reset_token()
    {

        var sanitized = RequestLogSanitizer.SanitizePath(
            new PathString("/api/v1/auth/reset-password"),
            new QueryString("?token=abc123&source=email"));

        Assert.Equal($"/api/v1/auth/reset-password?token={SensitiveData.Placeholder}&source=email", sanitized);
    }

    [Fact]
    public void Redacts_personal_data_but_keeps_the_parameter_name()
    {

        var sanitized = RequestLogSanitizer.SanitizePath(
            new PathString("/api/v1/lgpd/data-subjects/export"),
            new QueryString("?email=titular@example.com"));

        Assert.Equal($"/api/v1/lgpd/data-subjects/export?email={SensitiveData.Placeholder}", sanitized);
    }

    [Fact]
    public void Redacts_by_field_name_in_any_casing_or_composition()
    {
        var sanitized = RequestLogSanitizer.SanitizePath(
            new PathString("/x"),
            new QueryString("?AccessToken=1&refreshToken=2&clientSecret=3&ok=4"));

        Assert.Equal(
            $"/x?AccessToken={SensitiveData.Placeholder}&refreshToken={SensitiveData.Placeholder}" +
            $"&clientSecret={SensitiveData.Placeholder}&ok=4",
            sanitized);
    }

    [Fact]
    public void Keeps_a_flag_without_value()
    {
        var sanitized = RequestLogSanitizer.SanitizePath(new PathString("/x"), new QueryString("?onlyActive"));

        Assert.Equal("/x?onlyActive", sanitized);
    }
}

public sealed class SensitiveDataTests
{
    [Theory]
    [InlineData("password")]
    [InlineData("Senha")]
    [InlineData("accessToken")]
    [InlineData("REFRESH_TOKEN")]
    [InlineData("Authorization")]
    [InlineData("ClientSecret")]
    [InlineData("ConnectionStrings__Default")]
    [InlineData("captchaToken")]
    [InlineData("passwordHash")]
    public void Recognises_a_secret_by_the_field_name(string field)
    {
        Assert.True(SensitiveData.IsSecret(field));
        Assert.Equal(SensitiveData.Placeholder, SensitiveData.Redact(field, "valor real"));
    }

    [Theory]
    [InlineData("email")]
    [InlineData("contactEmail")]
    [InlineData("cpf")]
    [InlineData("telefone")]
    public void Recognises_personal_data_by_the_field_name(string field)
    {
        Assert.True(SensitiveData.IsPersonal(field));
        Assert.False(SensitiveData.IsSecret(field));
    }

    [Theory]
    [InlineData("page")]
    [InlineData("stageId")]
    [InlineData("title")]
    [InlineData("expectedValue")]
    public void Leaves_operational_fields_alone(string field)
    {

        Assert.False(SensitiveData.ShouldRedact(field));
        Assert.Equal("valor real", SensitiveData.Redact(field, "valor real"));
    }

    [Fact]
    public void Null_value_stays_null()
    {
        Assert.Null(SensitiveData.Redact("password", null));
    }

    [Fact]
    public void Empty_field_name_is_not_sensitive()
    {
        Assert.False(SensitiveData.ShouldRedact(""));
        Assert.False(SensitiveData.ShouldRedact("   "));
    }
}
