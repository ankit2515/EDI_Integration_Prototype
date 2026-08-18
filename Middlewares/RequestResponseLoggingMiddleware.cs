using System.Numerics;
/*
Definition: Logs both incoming requests and outgoing responses.

Usage: Placed in pipeline for monitoring, debugging, and auditing.

Importance: Helps track API activity, measure performance, and diagnose issues by capturing request/response data.  */

using System.Diagnostics; //Provides Stopwatch for measuring request/response execution time.
using Microsoft.Extensions.Logging;

namespace EDI_Integration_Prototype.Middlewares
{
    //Defines middleware that logs incoming requests and outgoing responses for monitoring and debugging.
    public class RequestResponseLoggingMiddleware
    {
        private readonly RequestDelegate _next; //Holds reference to the next middleware in the pipeline; ensures request flow continues
        private readonly ILogger<RequestResponseLoggingMiddleware> _logger; //Logger dependency for recording exception details.
        public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;

        }

        //Core middleware method; intercepts request/response and logs details.
        public async Task InvokeAsync(HttpContext context)
        {
            var stopwatch = Stopwatch.StartNew(); //Starts timing request execution for performance monitoring.
            var request = await FormatRequest(context.Request); //Reads and formats request body for logging.

            // Logs request method, path, and body for traceability.
            _logger.LogInformation("Incoming Request: {Method} {Path} | Body: {Body}",
                context.Request.Method,
                context.Request.Path,request);


            var originalBodyStream = context.Request.Body; //Saves original request body stream.
            using var responseBody = new MemoryStream(); //Creates temporary stream to capture response body.
            context.Request.Body = responseBody;//Redirects request body to memory stream for logging.

            try
            {
                await _next(context); //Passes request to next middleware; continues pipeline execution.

                var response = await FormatResponse(context.Response); //Reads and formats response body for logging.
                stopwatch.Stop(); // Stops timer to measure total request duration.

                //Logs response status, duration, and body for diagnostics.
                _logger.LogInformation("Outgoing Response: {Method} {Path} | Status: {StatusCode} | Duration: {Duration}ms | Body: {Body}",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                response);

            }
            finally 
            {
                //Restores original body stream to ensure response is sent correctly.
                await responseBody.CopyToAsync(originalBodyStream);
                context.Response.Body = originalBodyStream;
            }
        }

        // Helper method to read request body safely.
        private static async Task<string> FormatRequest (HttpRequest request)
        {
            request.EnableBuffering(); //Allows request body to be read multiple times.

            //Reads request body content.
            var body = await new StreamReader (request.Body).ReadToEndAsync();

            request.Body.Position = 0; //Resets stream position so pipeline can re-read body.

            return string.IsNullOrEmpty(body) ? "[empty]" : body; //Returns body or placeholder if empty.
        }

        //Helper method to read response body safely.
        private static async Task<string> FormatResponse(HttpResponse response)
        {
            response.Body.Seek(0, SeekOrigin.Begin); //Resets stream to beginning for reading.

            var body = await new StreamReader(response.Body).ReadToEndAsync(); //Reads response body content.

            response.Body.Seek (0, SeekOrigin.Begin); //Resets stream again so response can be sent.

            return string.IsNullOrEmpty(body) ? "[empty]" : body; //Returns body or placeholder if empty.
        }
    }
}


/*
HttpRequest: 
Represents the incoming client request inside HttpContext. 
Usage: Provides access to request data like headers, query strings, route info, and body. 
Importance: Allows middleware to inspect or log what the client sent to the server.

HttpResponse: 
Represents the outgoing server response inside HttpContext. 
Usage: Provides access to response data like status code, headers, and body content. 
Importance: Enables middleware to modify or log what the server sends back to the client.

Relation with HttpContext: HttpContext is the container for the entire HTTP transaction, 
holding both HttpRequest (input) and HttpResponse (output) so middleware can process 
requests and generate consistent responses.
*/
