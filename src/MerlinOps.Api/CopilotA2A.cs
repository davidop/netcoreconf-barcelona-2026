using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace MerlinOps.Api;

/// <summary>
/// A2A adapter over the delegation core (docs/copilot-studio-compatibility.md, row 2). JSON-RPC binding only: no streaming,
/// no tasks, no push notifications; every reply is an A2A message.
/// It speaks A2A 0.3 (<c>message/send</c>, the method Learn shows Copilot Studio sending) and A2A 1.0 (<c>SendMessage</c>),
/// because Learn does not say which version the Microsoft Copilot harness client uses.
/// Copilot Studio sends the full chat history in the message metadata. The adapter reads the text parts only to find
/// "INC-2042" and exactly one allow-listed scenario identifier; there is no default scenario, so a paraphrase can never
/// turn into a silent PASS. The message, its parts and its metadata are never logged, stored or echoed. The mission itself is the same LOCAL + SYNTHETIC command as the REST fallback, behind the same policy.
/// Disabled unless <see cref="CopilotDelegationOptions.A2AEnabled"/> is set; no packages beyond ASP.NET Core.
/// </summary>
public static partial class CopilotA2A
{
    /// <summary>Under the delegation prefix, so the DelegationOnly public surface needs no new exception.</summary>
    public const string Prefix = "/api/integrations/copilot/a2a";

    /// <summary>Copilot Studio forwards the whole conversation, so the bound is larger than the REST body's.</summary>
    public const int MaxBodyBytes = 256 * 1024;

    private enum Protocol { V03, V10 }

    public static string? ValidatePublicBaseUrl(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return "must be an absolute URL.";
        if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) || uri.AbsolutePath != "/")
            return "must be a base URL without path, query or fragment.";
        if (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)) return null;
        return "must use HTTPS (plain HTTP only on loopback).";
    }

    public static void MapCopilotA2A(this WebApplication app, CopilotDelegationOptions options)
    {
        var baseUrl = options.A2APublicBaseUrl!.TrimEnd('/');
        // The card is public metadata: it carries the endpoint URL and nothing tenant-specific.
        // New experience: the wizard takes the card URL. Classic page: endpoint + /.well-known/agent.json.
        app.MapGet(Prefix + "/.well-known/agent-card.json", () => Results.Json(Card(baseUrl)));
        app.MapGet(Prefix + "/.well-known/agent.json", () => Results.Json(Card(baseUrl)));
        app.MapPost(Prefix, HandleAsync).RequireAuthorization("CopilotDelegationCaller");
    }

    public static JsonObject Card(string baseUrl)
    {
        var url = baseUrl.TrimEnd('/') + Prefix;
        return new JsonObject
        {
            ["protocolVersion"] = "0.3.0",
            ["name"] = "MerlinOps",
            ["description"] =
                "Evalúa el incidente sintético INC-2042 con el flujo local de Microsoft Agent Framework de MerlinOps y devuelve " +
                "la decisión técnica (PASS o DENY) con su evidencia. El mensaje debe nombrar INC-2042 y un identificador de escenario. " +
                "Datos LOCAL + SYNTHETIC. No aprueba cambios, no publica y no escribe en la nube: un PASS técnico no es una aprobación.",
            ["url"] = url,
            ["preferredTransport"] = "JSONRPC",
            ["supportedInterfaces"] = new JsonArray(
                new JsonObject { ["url"] = url, ["protocolBinding"] = "JSONRPC", ["protocolVersion"] = "1.0" },
                new JsonObject { ["url"] = url, ["protocolBinding"] = "JSONRPC", ["protocolVersion"] = "0.3" }),
            ["version"] = "1.0.0",
            ["capabilities"] = new JsonObject { ["streaming"] = false, ["pushNotifications"] = false },
            ["defaultInputModes"] = new JsonArray("text/plain"),
            ["defaultOutputModes"] = new JsonArray("text/plain"),
            ["skills"] = new JsonArray(new JsonObject
            {
                ["id"] = "evaluate-incident",
                ["name"] = "Evaluar INC-2042",
                ["description"] =
                    "Ejecuta la evaluación de gobernanza de INC-2042 y responde con la decisión técnica, el motivo, " +
                    "las llamadas a herramientas v1 → v2 y el estado de la aprobación humana. El mensaje debe incluir " +
                    "exactamente uno de estos identificadores de escenario: " + ScenarioGuide + ".",
                ["tags"] = new JsonArray("incident", "governance", "synthetic"),
                ["examples"] = new JsonArray(
                    "Evalúa INC-2042 con el escenario incident-improvement",
                    "Evalúa INC-2042 con el escenario incident-policy-block"),
            }),
        };
    }

    private static async Task<IResult> HandleAsync(HttpContext context, CopilotDelegationService service, IOptions<CopilotDelegationOptions> options)
    {
        var ct = context.RequestAborted;
        // Bounded read: also covers chunked requests that declare no Content-Length.
        var buffer = new byte[MaxBodyBytes + 1];
        int total = 0, read;
        while ((read = await context.Request.Body.ReadAsync(buffer.AsMemory(total), ct)) > 0)
        {
            total += read;
            if (total > MaxBodyBytes) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        JsonDocument document;
        try { document = JsonDocument.Parse(buffer.AsMemory(0, total)); }
        catch (JsonException) { return Error(null, -32700, "Parse error"); }

        using (document)
        {
            var root = document.RootElement;
            var id = IdOf(root);
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("jsonrpc", out var jsonrpc) || jsonrpc.ValueKind != JsonValueKind.String || jsonrpc.GetString() != "2.0"
                || id is null
                || !root.TryGetProperty("method", out var method) || method.ValueKind != JsonValueKind.String)
                return Error(id, -32600, "Invalid Request");

            Protocol protocol;
            switch (method.GetString())
            {
                case "message/send": protocol = Protocol.V03; break;
                case "SendMessage": protocol = Protocol.V10; break;
                default: return Error(id, -32601, "Method not found");
            }
            Activity.Current?.SetTag("merlinops.transport", protocol == Protocol.V03 ? "a2a-0.3" : "a2a-1.0");

            if (!TryReadMessage(root, out var messageId, out var contextId, out var text))
                return Error(id, -32602, "Invalid params");

            if (text.IndexOf(DelegationContract.IncidentId, StringComparison.OrdinalIgnoreCase) < 0)
                return Reply(id, protocol, contextId,
                    "MerlinOps solo evalúa el incidente sintético INC-2042; pide, por ejemplo, «Evalúa INC-2042 con el escenario incident-improvement». No se ha iniciado ninguna misión.", null);

            // Exactly one identifier, never a default: a paraphrase must not become a silent PASS on stage.
            var named = IncidentImprovementEngine.Cases.Where(c => NamesScenario(text, c)).ToArray();
            if (named.Length != 1)
                return Reply(id, protocol, contextId,
                    (named.Length == 0 ? "Indica el escenario con su identificador: " : "Indica un solo escenario: ")
                    + ScenarioGuide + ". No se ha iniciado ninguna misión.", null);

            // The A2A messageId is the idempotency key: a client retry of the same message joins the same mission.
            var request = new DelegationRequest(DelegationContract.IncidentId, "a2a:" + messageId, named[0]);
            var actor = DelegationClaims.Actor(context.User)!;
            var result = service.Submit(actor, request);
            if (result.Kind == DelegationResultKind.Conflict) return Error(id, -32602, "messageId reused with a different request");
            if (result.Kind == DelegationResultKind.Busy)
                return Reply(id, protocol, contextId,
                    "Hay otra misión de MerlinOps en curso; vuelve a pedirlo en unos segundos. No se ha iniciado ninguna misión nueva.", null);

            var missionId = result.Receipt!.MissionId;
            var wait = TimeSpan.FromSeconds(Math.Clamp(options.Value.A2AResultWaitSeconds, 0, 100));
            try { await service.WhenCompleted(missionId).WaitAsync(wait, ct); }
            catch (TimeoutException) { /* Reply with the acknowledgement; the console still shows the result. */ }

            var view = service.Find(missionId, actor, isOperator: false)!;
            return Reply(id, protocol, contextId, Describe(view), view);
        }
    }

    /// <summary>Spanish stage copy built only from the allow-listed mission view; never from the caller's text.</summary>
    public static string Describe(MissionView view)
    {
        var text = new StringBuilder()
            .Append("Misión ").Append(view.MissionId).Append(" · ").Append(DelegationContract.IncidentId)
            .Append(" · escenario ").Append(view.Scenario).Append(" · traceId ").Append(view.TraceId)
            .Append(" · datos LOCAL + SYNTHETIC.");
        switch (view.Status)
        {
            case "COMPLETED":
                text.Append(" Decisión técnica: ").Append(view.TechnicalDecision).Append(" (").Append(view.DecisionReason).Append(").")
                    .Append(" Estado: ").Append(view.Outcome).Append('.');
                if (view.V1ToolCalls is { } v1 && view.V2ToolCalls is { } v2)
                    text.Append(" Llamadas a herramientas v1 → v2: ").Append(v1).Append(" → ").Append(v2).Append('.');
                if (view.ModelStatus is { } model) text.Append(" Modelo: ").Append(model).Append('.');
                text.Append(" Aprobación humana: ").Append(view.HumanApproval).Append('.');
                // Only a verified review through the review route records APPROVED; chat text never approves.
                if (view.TechnicalDecision == "PASS")
                    text.Append(" Un PASS técnico no es una aprobación: solo cuenta la revisión verificada de una persona con el rol de operador.");
                break;
            case "PENDING_EVALUATION" or "RUNNING":
                text.Append(" Aceptada y en evaluación. Esto es un acuse, no un resultado ni una aprobación.");
                break;
            default:
                text.Append(" Estado: ").Append(view.Status).Append(". No hay resultado.");
                break;
        }
        return text.Append(" No se ha desplegado nada y no hay escrituras en la nube.").ToString();
    }

    private static bool TryReadMessage(JsonElement root, out string messageId, out string? contextId, out string text)
    {
        messageId = ""; contextId = null; text = "";
        if (!root.TryGetProperty("params", out var parameters) || parameters.ValueKind != JsonValueKind.Object
            || !parameters.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object
            || !message.TryGetProperty("messageId", out var idElement) || idElement.ValueKind != JsonValueKind.String
            || !message.TryGetProperty("parts", out var parts) || parts.ValueKind != JsonValueKind.Array)
            return false;

        var candidate = idElement.GetString()!;
        if (!SafeId().IsMatch(candidate) || candidate.Length is < 4 or > 76) return false;
        messageId = candidate;

        // Echo the contextId only when it is an opaque identifier; anything else is dropped, never reflected.
        if (message.TryGetProperty("contextId", out var ctx) && ctx.ValueKind == JsonValueKind.String
            && ctx.GetString() is { Length: > 0 and <= 128 } value && SafeId().IsMatch(value))
            contextId = value;

        var builder = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            if (part.ValueKind != JsonValueKind.Object || !part.TryGetProperty("text", out var partText) || partText.ValueKind != JsonValueKind.String)
                continue;
            // A2A 0.3 tags parts with kind; 1.0 parts carry only the populated field.
            if (part.TryGetProperty("kind", out var kind) && !(kind.ValueKind == JsonValueKind.String && kind.GetString() == "text"))
                continue;
            builder.Append(partText.GetString()).Append('\n');
        }
        text = builder.ToString();
        return true;
    }

    private static bool NamesScenario(string text, string scenario)
    {
        for (var at = text.IndexOf(scenario, StringComparison.OrdinalIgnoreCase); at >= 0;
             at = text.IndexOf(scenario, at + 1, StringComparison.OrdinalIgnoreCase))
        {
            var end = at + scenario.Length;
            if ((at == 0 || !IsTokenChar(text[at - 1])) && (end == text.Length || !IsTokenChar(text[end]))) return true;
        }
        return false;
    }

    /// <summary>Scenario IDs with what each one means, so the orchestrator can map a request to an identifier.</summary>
    private const string ScenarioGuide =
        "incident-improvement (la mejora propuesta: menos llamadas de diagnóstico duplicadas), " +
        "incident-policy-block (la propuesta de ocho reintentos, que la política bloquea), " +
        "incident-regression (la mejora con regresión de calidad y rollback local) o " +
        "incident-missing-evidence (la evaluación sin traza de evidencia)";

    private static bool IsTokenChar(char c) => char.IsAsciiLetterOrDigit(c) || c == '-';

    private static JsonNode? IdOf(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty("id", out var id) && id.ValueKind is JsonValueKind.String or JsonValueKind.Number
            ? JsonNode.Parse(id.GetRawText())
            : null;

    private static IResult Reply(JsonNode? id, Protocol protocol, string? contextId, string text, MissionView? view)
    {
        var metadata = new JsonObject { ["merlinops.provenance"] = "LOCAL_SYNTHETIC", ["merlinops.cloudWritesEnabled"] = false };
        if (view is not null)
        {
            metadata["merlinops.missionId"] = view.MissionId;
            // Same value the REST GetMission returns to the same caller: the App Insights operation ID, no user data.
            metadata["merlinops.traceId"] = view.TraceId;
            metadata["merlinops.status"] = view.Status;
        }

        var message = new JsonObject { ["messageId"] = Guid.NewGuid().ToString() };
        if (contextId is not null) message["contextId"] = contextId;
        JsonNode result;
        if (protocol == Protocol.V03)
        {
            message["kind"] = "message";
            message["role"] = "agent";
            message["parts"] = new JsonArray(new JsonObject { ["kind"] = "text", ["text"] = text });
            message["metadata"] = metadata;
            result = message;
        }
        else
        {
            message["role"] = "ROLE_AGENT";
            message["parts"] = new JsonArray(new JsonObject { ["text"] = text });
            message["metadata"] = metadata;
            result = new JsonObject { ["message"] = message };
        }
        return Results.Json(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result });
    }

    private static IResult Error(JsonNode? id, int code, string message) =>
        Results.Json(new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id,
            ["error"] = new JsonObject { ["code"] = code, ["message"] = message },
        });

    [GeneratedRegex("^[A-Za-z0-9._:-]+$")]
    private static partial Regex SafeId();
}
