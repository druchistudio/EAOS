using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EAOS.Host.PlatformFoundation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EAOS.Host.Tests;

public sealed class PaymentVerificationTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-payments-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private static readonly byte[] Receipt = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01];

    private OnboardingService Create() => new(_directory, new TenantDatabaseOptions { NamePrefix = _prefix });

    [Fact]
    public async Task Manual_payment_is_verified_once_and_only_then_provisions()
    {
        var service = Create();
        var commerceTenant = service.RegisterTenant("North Trading", "north-pay@example.com", "+919800000001");
        var academicTenant = service.RegisterTenant("North Campus", "campus-pay@example.com", "+919800000001");
        var commerce = Quote(service, commerceTenant.Id, "commerce", "commerce-silver", ["online-ordering", "accounts"], ["credit-collections"]);
        var academic = Quote(service, academicTenant.Id, "academy", "academy-intermediate", [], ["accounts"]);
        Assert.NotEqual(commerce.InvoiceNumber, academic.InvoiceNumber);

        var mismatch = Assert.Throws<OnboardingException>(() => service.SubmitPayment(commerce.CheckoutId, Cash(commerceTenant.Id, 1m), null));
        Assert.Equal("payment-mismatch", mismatch.Code);
        var missingReference = Assert.Throws<OnboardingException>(() => service.SubmitPayment(commerce.CheckoutId, new PayRequest
        {
            TenantId = commerceTenant.Id,
            MethodId = "bank-transfer",
            PaymentDate = "2026-12-01",
            Amount = commerce.AmountDue
        }, ReceiptProof()));
        Assert.Equal("reference-required", missingReference.Code);
        var invalidMethod = Assert.Throws<OnboardingException>(() => service.SubmitPayment(commerce.CheckoutId, new PayRequest
        {
            TenantId = commerceTenant.Id,
            MethodId = "razorpay",
            PaymentDate = "2026-12-01",
            Amount = commerce.AmountDue
        }, null));
        Assert.Equal("invalid-payment-method", invalidMethod.Code);
        var foreign = Assert.Throws<OnboardingException>(() => service.SubmitPayment(commerce.CheckoutId, Cash(academicTenant.Id, commerce.AmountDue), null));
        Assert.Equal("invoice-forbidden", foreign.Code);

        var submitted = service.SubmitPayment(commerce.CheckoutId, Transfer(commerceTenant.Id, commerce.AmountDue, "NEFT-COMMERCE-1"), ReceiptProof());
        Assert.Equal("Verification in Progress", submitted.Status);
        Assert.False(submitted.Provisioned);
        Assert.Equal(0, InstanceCount());
        var duplicate = Assert.Throws<OnboardingException>(() => service.SubmitPayment(academic.CheckoutId, Transfer(academicTenant.Id, academic.AmountDue, "neft-commerce-1"), ReceiptProof()));
        Assert.Equal("duplicate-reference", duplicate.Code);
        var pending = Assert.Throws<OnboardingException>(() => service.Provision(commerce.CheckoutId));
        Assert.Equal("payment-required", pending.Code);

        var customer = Assert.Throws<OnboardingException>(() => service.VerifyPayment(submitted.PaymentId, commerceTenant.Id, "I approve my own payment."));
        Assert.Equal("payment-forbidden", customer.Code);
        var stranger = Assert.Throws<OnboardingException>(() => service.VerifyPayment(submitted.PaymentId, "other-admin", "Receipt matches the invoice."));
        Assert.Equal("payment-forbidden", stranger.Code);
        Assert.Equal("Verification in Progress", service.CustomerPaymentStatus(commerce.CheckoutId, commerceTenant.Id).Status);

        var asked = service.RequestResubmission(submitted.PaymentId, "eaos-admin", "Send a readable receipt and the bank reference.");
        Assert.Equal("Resubmission Required", asked.Status);
        Assert.Equal("Send a readable receipt and the bank reference.", service.CustomerPaymentStatus(commerce.CheckoutId, commerceTenant.Id).CustomerMessage);
        var corrected = service.SubmitPayment(commerce.CheckoutId, Transfer(commerceTenant.Id, commerce.AmountDue, "NEFT-COMMERCE-2"), ReceiptProof());
        Assert.Equal(submitted.PaymentId, corrected.PaymentId);
        Assert.Equal("Verification in Progress", corrected.Status);
        var rejected = service.RejectPayment(submitted.PaymentId, "eaos-admin", "The receipt amount is unreadable.");
        Assert.Equal("Payment Rejected", rejected.Status);
        Assert.Equal("The receipt amount is unreadable.", service.CustomerPaymentStatus(commerce.CheckoutId, commerceTenant.Id).CustomerMessage);
        var rejectedProvision = Assert.Throws<OnboardingException>(() => service.Provision(commerce.CheckoutId));
        Assert.Equal("payment-required", rejectedProvision.Code);
        var invalid = Assert.Throws<OnboardingException>(() => service.VerifyPayment(submitted.PaymentId, "eaos-admin", "Receipt matches the invoice."));
        Assert.Equal("invalid-transition", invalid.Code);
        corrected = service.SubmitPayment(commerce.CheckoutId, Transfer(commerceTenant.Id, commerce.AmountDue, "NEFT-COMMERCE-3"), ReceiptProof());
        Assert.Equal("Verification in Progress", corrected.Status);

        service.ProvisionFailuresRemaining = 1;
        var verified = service.VerifyPayment(submitted.PaymentId, "eaos-admin", "Corrected receipt matches the server invoice.");
        Assert.Equal("Payment Verified", verified.Status);
        Assert.False(verified.Provisioned);
        var failed = new OnboardingStore(_directory).Load();
        var payment = failed.Payments.Single(item => item.Id == submitted.PaymentId);
        Assert.Equal("Verified", payment.State);
        Assert.Equal("paid", failed.Invoices.Single(item => item.Number == commerce.InvoiceNumber).Status);
        Assert.Equal("Failed", failed.Instances.Single().ProvisioningState);

        var retried = service.Provision(commerce.CheckoutId);
        Assert.Equal("ready", retried.Status);
        Assert.Equal("Payment Verified", service.CustomerPaymentStatus(commerce.CheckoutId, commerceTenant.Id).Status);
        Assert.Equal(1, InstanceCount());

        var again = await Task.WhenAll(
            Task.Run(() => service.VerifyPayment(submitted.PaymentId, "eaos-admin", "Repeated approval must not create another instance.")),
            Task.Run(() => service.VerifyPayment(submitted.PaymentId, "eaos-admin", "Repeated approval must not create another instance.")));
        Assert.Equal(retried.InstanceId, again[0].InstanceId);
        Assert.Equal(retried.InstanceId, again[1].InstanceId);
        Assert.Equal(1, InstanceCount());

        var academicPayment = service.SubmitPayment(academic.CheckoutId, Cash(academicTenant.Id, academic.AmountDue), null);
        Assert.NotEqual(commerce.InvoiceNumber, academicPayment.InvoiceNumber);
        var hidden = Assert.Throws<OnboardingException>(() => service.CustomerPaymentStatus(academic.CheckoutId, commerceTenant.Id));
        Assert.Equal("invoice-forbidden", hidden.Code);
        Assert.Empty(service.ReviewPayments("eaos-admin", "Verified", "academy", null, null, null));
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var listed = service.ReviewPayments("eaos-admin", "UnderVerification", "academy", today, today, academic.InvoiceNumber);
        Assert.Equal(academicPayment.PaymentId, listed.Single().PaymentId);

        var academicVerified = service.VerifyPayment(academicPayment.PaymentId, "eaos-admin", "Cash receipt matches the academic invoice.");
        Assert.True(academicVerified.Provisioned);
        Assert.NotEqual(retried.InstanceId, academicVerified.InstanceId);
        var settled = new OnboardingStore(_directory).Load();
        Assert.Equal(2, settled.Payments.Count);
        Assert.Contains(settled.PaymentAudits, item =>
            item.PaymentId == submitted.PaymentId
            && item.ActorId == "eaos-admin"
            && item.PreviousState == "UnderVerification"
            && item.NewState == "Verified");
        var proof = service.AdministratorProof("eaos-admin", submitted.PaymentId);
        Assert.Equal(Receipt, proof.Bytes);
        var proofs = Directory.GetFiles(Path.Combine(_directory, "payment-proofs"));
        Assert.NotEmpty(proofs);
        Assert.All(proofs, path =>
        {
            var name = Path.GetFileName(path);
            Assert.StartsWith("proof-", name, StringComparison.Ordinal);
            Assert.EndsWith(".png", name, StringComparison.Ordinal);
            Assert.DoesNotContain("receipt", name, StringComparison.OrdinalIgnoreCase);
        });
        Assert.False(File.Exists(Path.Combine(_directory, "control-plane.json")));
    }

    [Fact]
    public async Task Payment_http_rejects_customers_and_accepts_an_authorized_verifier()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("PlatformFoundation:Directory", _directory);
            builder.UseSetting("TenantDatabases:NamePrefix", _prefix);
        });
        using var client = factory.CreateClient();
        var tenant = await (await client.PostAsJsonAsync("/api/v1/platform/onboarding/tenants", new { organizationName = "HTTP Trading", adminEmail = "http@example.com", mobileNumber = "+919800000001" })).Content.ReadFromJsonAsync<JsonElement>();
        var tenantId = tenant.GetProperty("id").GetString();
        var quote = await (await client.PostAsJsonAsync("/api/v1/platform/onboarding/quotes", new { tenantId, applicationCode = "commerce", planId = "commerce-diamond", selectedPluginIds = new[] { "accounts" } })).Content.ReadFromJsonAsync<JsonElement>();
        using var form = new MultipartFormDataContent
        {
            { new StringContent(tenantId!), "tenantId" },
            { new StringContent("bank-transfer"), "methodId" },
            { new StringContent("NEFT-HTTP-1"), "reference" },
            { new StringContent("2026-12-01"), "paymentDate" },
            { new StringContent("179.00"), "amount" }
        };
        var proofContent = new ByteArrayContent(Receipt);
        proofContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        form.Add(proofContent, "proof", "../public/receipt.png");
        var paid = await client.PostAsync($"/api/v1/platform/onboarding/checkouts/{quote.GetProperty("checkoutId").GetString()}/pay", form);
        var paidBody = await paid.Content.ReadAsStringAsync();
        Assert.True(paid.StatusCode == HttpStatusCode.OK, paidBody);
        var paymentId = JsonDocument.Parse(paidBody).RootElement.GetProperty("paymentId").GetString();

        var missing = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/platform/payments/{paymentId}/verify")
        {
            Content = JsonContent.Create(new { note = "Receipt matches the server invoice." })
        };
        missing.Headers.Add("X-EAOS-Platform-Actor", "eaos-admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(missing)).StatusCode);

        var self = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/platform/payments/{paymentId}/verify")
        {
            Content = JsonContent.Create(new { note = "I approve my own payment." })
        };
        self.Headers.Add("X-EAOS-Platform-Actor", tenantId);
        self.Headers.Add("X-EAOS-Platform-Permission", "payment-verification");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(self)).StatusCode);

        var approved = Decision(paymentId!);
        var verified = await client.SendAsync(approved);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        Assert.Equal("Payment Verified", (await verified.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        var repeated = await client.SendAsync(Decision(paymentId!));
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        Assert.Equal(1, InstanceCount());

        var proofRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/platform/payments/{paymentId}/proof");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(proofRequest)).StatusCode);
        proofRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/platform/payments/{paymentId}/proof");
        proofRequest.Headers.Add("X-EAOS-Platform-Actor", "eaos-admin");
        proofRequest.Headers.Add("X-EAOS-Platform-Permission", "payment-verification");
        var proof = await client.SendAsync(proofRequest);
        Assert.Equal(HttpStatusCode.OK, proof.StatusCode);
        Assert.Equal(Receipt, await proof.Content.ReadAsByteArrayAsync());
    }

    public void Dispose()
    {
        new TenantSqlDatabase(new TenantDatabaseOptions { NamePrefix = _prefix }).DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private int InstanceCount()
    {
        return new OnboardingStore(_directory).Load().Instances.Count;
    }

    private static HttpRequestMessage Decision(string paymentId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/platform/payments/{paymentId}/verify")
        {
            Content = JsonContent.Create(new { note = "Receipt matches the server invoice." })
        };
        request.Headers.Add("X-EAOS-Platform-Actor", "eaos-admin");
        request.Headers.Add("X-EAOS-Platform-Permission", "payment-verification");
        return request;
    }

    private static QuoteView Quote(OnboardingService service, string tenantId, string application, string planId, string[] selected, string[] approved) =>
        service.Quote(new QuoteRequest
        {
            TenantId = tenantId,
            ApplicationCode = application,
            PlanId = planId,
            SelectedPluginIds = selected,
            ApprovedDependencyIds = approved
        });

    private static PayRequest Cash(string tenantId, decimal amount) => new()
    {
        TenantId = tenantId,
        MethodId = "cash",
        PaymentDate = "2026-12-01",
        Amount = amount
    };

    private static PayRequest Transfer(string tenantId, decimal amount, string reference) => new()
    {
        TenantId = tenantId,
        MethodId = "bank-transfer",
        Reference = reference,
        PaymentDate = "2026-12-01",
        Amount = amount
    };

    private static PaymentProof ReceiptProof() => new("image/png", Receipt);
}
