using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PharmacyManagement.API.Exceptions;
using PharmacyManagement.API.Middleware;

namespace PharmacyManagement.Tests.Middleware;

public sealed class ExceptionHandlingMiddlewareTests
{
    [Theory]
    [InlineData(typeof(BadRequestException), 400)]
    [InlineData(typeof(UnauthorizedException), 401)]
    [InlineData(typeof(ForbiddenException), 403)]
    [InlineData(typeof(NotFoundException), 404)]
    [InlineData(typeof(ConflictException), 409)]
    [InlineData(typeof(UnprocessableEntityException), 422)]
    public async Task InvokeAsync_ApiExceptions_ReturnMatchingProblemDetails(Type exceptionType, int expectedStatus)
    {
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Test error detail")!;
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw exception,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        var context = CreateHttpContext();
        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
        Assert.StartsWith("application/problem+json", context.Response.ContentType, StringComparison.OrdinalIgnoreCase);

        var problem = await DeserializeProblemDetailsAsync(context.Response.Body);
        Assert.Equal(expectedStatus, problem.Status);
        Assert.Equal("Test error detail", problem.Detail);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public async Task InvokeAsync_ConcurrencyException_Returns409ProblemDetails()
    {
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new DbUpdateConcurrencyException("Concurrency error"),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        var context = CreateHttpContext();
        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_UnhandledException_ReturnsSanitized500ProblemDetails()
    {
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("Sensitive database connection detail"),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        var context = CreateHttpContext();
        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        var problem = await DeserializeProblemDetailsAsync(context.Response.Body);
        Assert.DoesNotContain("Sensitive", problem.Detail ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<ProblemDetails> DeserializeProblemDetailsAsync(Stream body)
    {
        body.Position = 0;
        return (await JsonSerializer.DeserializeAsync<ProblemDetails>(
            body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web)))!;
    }
}
