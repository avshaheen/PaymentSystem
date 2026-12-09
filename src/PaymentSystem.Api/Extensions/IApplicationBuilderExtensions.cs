namespace PaymentSystem.Api.Extensions;

public static class IApplicationBuilderExtensions
{
    public static WebApplication UseProjectPipeline(this WebApplication app)
    {
        app.UseExceptionHandler("/error");

        // Swagger is the only UI, so it's on in every environment.
        app.UseSwagger();
        app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Payment System API v1"));

        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }
}
