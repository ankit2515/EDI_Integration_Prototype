using System.Net; //Imports HTTP status codes (like 500) to standardize error responses.
using System.Text.Json; //Provides JSON serialization for structured API output.
using Microsoft.Extensions.Logging; //Enables logging of exceptions for monitoring and debugging.

namespace EDI_Integration_Prototype.Middlewares
{
    // Defines a middleware class that globally handles exceptions in ASP.NET Core.
    public class GlobalExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next; //Holds reference to the next middleware in the pipeline; ensures request flow continues
        private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger; //Logger dependency for recording exception details.
        public GlobalExceptionHandlingMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlingMiddleware> logger)
        {
            _next=  next;
            _logger= logger;

        }

        //Core middleware method; wraps request execution in try-catch for global error handling.
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context); //Executes next middleware; normal request flow continues if no exception occurs.
            }
            catch (Exception ex)  //Captures any unhandled exception thrown in pipeline.
            {
                _logger.LogError(ex, "An unhandled exception occurred while processing the request.");

                await HandleExceptionAsync(context, ex);
            }
        }

        //Helper method to build and send error response.
        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json"; //Ensures response format is JSON (important for APIs).
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError; //Sets HTTP 500 status code to indicate server failure.

            var response = new
            {
                StatusCode = context.Response.StatusCode,
                Message = "An internal server error occurred. Please try again later.",
                Detail = exception.Message
            };

            // Serializes error object into camelCase JSON for consistency with API standards.
            var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            return context.Response.WriteAsync(jsonResponse); //Sends JSON error payload back to client; ensures graceful failure handling.
        }
    }
}
/*
HttpContext: Represents the current HTTP request and response in ASP.NET Core. ASP.NET Core object that encapsulates all HTTP-specific information about an individual request and response.

Usage: Provides access to request data (headers, body, user info) and allows writing responses.It holds details like request headers, query strings, route data, user identity, cookies, and the response object.

Importance: Enables middleware to handle errors gracefully by setting status codes, content type, 
and returning structured JSON to the client instead of exposing raw exceptions.


----Here it has been used because:
HttpContext is crucial because:

1. Response Handling → You set context.Response.StatusCode and context.Response.ContentType to return a proper error response.

2. Error Payload → You write a JSON error message back to the client using context.Response.WriteAsync(...).

3. Consistency → It ensures that no matter where an exception occurs in the pipeline, the client always gets a structured, predictable response.

*/
