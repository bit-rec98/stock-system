using System.Security.Claims;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc.Controllers;
using Serilog;
using Serilog.Events;

namespace StockSystem.API.Logging;

/// <summary>
/// Writes one log line per request, for every endpoint: which operation ran, who ran it and how it ended.
/// Request and response bodies, query strings, headers, tokens and email addresses are never logged.
/// </summary>
public static class OperationLogging
{
    private const string RequestIdHeader = "X-Request-Id";
    private const int MaxPathLength = 200;

    private const string MessageTemplate =
        "{Operation}: {RequestMethod} {RequestPath} -> {StatusCode} in {Elapsed:0} ms " +
        "(user {UserId}, role {Role}{Client}, request {RequestId})";

    public static IApplicationBuilder UseOperationLogging(this IApplicationBuilder app)
    {
        // Lets a caller quote the id that appears in the log. Set on starting so error handling cannot drop it.
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[RequestIdHeader] = context.TraceIdentifier;
                return Task.CompletedTask;
            });
            return next(context);
        });

        return app.UseSerilogRequestLogging(options =>
        {
            options.Logger = app.ApplicationServices.GetService<Serilog.ILogger>();
            options.MessageTemplate = MessageTemplate;
            options.GetLevel = (context, _, exception) => LevelFor(context, exception);
            options.GetMessageTemplateProperties = (context, _, elapsed, status) => new[]
            {
                Property("RequestMethod", context.Request.Method),
                Property("RequestPath", Sanitize(context.Request.Path.Value)),
                Property("StatusCode", status),
                Property("Elapsed", elapsed)
            };
            options.EnrichDiagnosticContext = Enrich;
        });
    }

    private static void Enrich(IDiagnosticContext diagnostics, HttpContext context)
    {
        var roles = string.Join(",", context.User.FindAll(ClaimTypes.Role).Select(c => c.Value));
        var status = context.Response.StatusCode;

        diagnostics.Set("Operation", OperationName(context));
        diagnostics.Set("UserId", context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous");
        diagnostics.Set("Role", roles.Length > 0 ? roles : "-");
        // The address is personal data, so it is recorded only for rejected or throttled requests (security events).
        diagnostics.Set("Client", status is StatusCodes.Status401Unauthorized or StatusCodes.Status429TooManyRequests
            ? $", client {context.Connection.RemoteIpAddress}"
            : string.Empty);
        diagnostics.Set("RequestId", context.TraceIdentifier);
    }

    /// <summary>"Products.Create" for controller actions; the route pattern for anything else.</summary>
    private static string OperationName(HttpContext context)
    {
        // The exception handler replaces the endpoint, so prefer the one it recorded.
        var endpoint = context.Features.Get<IExceptionHandlerFeature>()?.Endpoint ?? context.GetEndpoint();
        var action = endpoint?.Metadata.GetMetadata<ControllerActionDescriptor>();

        if (action != null) return $"{action.ControllerName}.{action.ActionName}";
        return (endpoint as RouteEndpoint)?.RoutePattern.RawText ?? "Unmatched";
    }

    private static LogEventLevel LevelFor(HttpContext context, Exception? exception)
    {
        if (exception != null || context.Response.StatusCode >= 500) return LogEventLevel.Error;

        // Health probes and CORS preflights are frequent noise: hidden at the production log level.
        if (context.Request.Path.StartsWithSegments("/health") || HttpMethods.IsOptions(context.Request.Method))
            return LogEventLevel.Debug;

        return context.Response.StatusCode >= 400 ? LogEventLevel.Warning : LogEventLevel.Information;
    }

    /// <summary>The path is caller-controlled: control characters could forge log lines.</summary>
    private static string Sanitize(string? path)
    {
        var value = new string((path ?? string.Empty).Select(c => char.IsControl(c) ? '_' : c).ToArray());
        return value.Length <= MaxPathLength ? value : value[..MaxPathLength];
    }

    private static LogEventProperty Property(string name, object value) => new(name, new ScalarValue(value));
}
