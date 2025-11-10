using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Amazon.Lambda.Core;
using Amazon.Lambda.APIGatewayEvents;
using Newtonsoft.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace EsepWebhook
{
    public class Function
    {
        private static readonly HttpClient httpClient = new HttpClient();

        public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
        {
            try
            {
                context.Logger.LogLine("Received request.");

                if (string.IsNullOrEmpty(request.Body))
                {
                    return new APIGatewayProxyResponse
                    {
                        StatusCode = 400,
                        Body = "Empty request body"
                    };
                }

                dynamic payload = JsonConvert.DeserializeObject(request.Body);
                string issueUrl = payload?.issue?.html_url;

                if (string.IsNullOrEmpty(issueUrl))
                {
                    context.Logger.LogLine("No issue.html_url found.");
                    return new APIGatewayProxyResponse
                    {
                        StatusCode = 200,
                        Body = "No issue link found."
                    };
                }

                // Slack webhook URL from environment variable
                string slackUrl = Environment.GetEnvironmentVariable("SLACK_URL");
                if (string.IsNullOrEmpty(slackUrl))
                {
                    context.Logger.LogLine("SLACK_URL not set.");
                    return new APIGatewayProxyResponse
                    {
                        StatusCode = 500,
                        Body = "Slack URL missing"
                    };
                }

                var slackMessage = new { text = $"New GitHub issue created: {issueUrl}" };
                var json = JsonConvert.SerializeObject(slackMessage);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync(slackUrl, content);
                string responseText = await response.Content.ReadAsStringAsync();

                context.Logger.LogLine($"Slack responded: {response.StatusCode} - {responseText}");

                return new APIGatewayProxyResponse
                {
                    StatusCode = 200,
                    Body = "Message sent to Slack"
                };
            }
            catch (Exception ex)
            {
                context.Logger.LogLine("Error: " + ex);
                return new APIGatewayProxyResponse
                {
                    StatusCode = 500,
                    Body = "Internal server error"
                };
            }
        }
    }
}
