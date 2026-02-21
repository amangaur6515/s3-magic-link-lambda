using Amazon.CloudFront.Model;
using Amazon.Lambda.Core;
using Amazon.Lambda.S3Events;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.SimpleEmail;
using Amazon.SimpleEmail.Model;
using System.Text;
using System.Threading.Tasks;


// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace s3_magic_link_lambda;

public class Function
{
    private readonly IAmazonS3 _s3client;
    private readonly IAmazonSimpleEmailService _sesClient;
    private const int expiryMin = 2;
    private const string toMail = "amangaur26515@gmail.com";
    private const string fromMail = "amangaur6515@gmail.com";
    private const string bucketName = "aman-test-6515";

    public Function()
    {
        var region = Amazon.RegionEndpoint.USEast1;
        _s3client = new AmazonS3Client(region);
        _sesClient = new AmazonSimpleEmailServiceClient(region);
    }

    /// <summary>
    /// A simple function that s3 event and mails the s3presigned url to a user
    /// 
    /// </summary>
    /// <param name="input">The event for the Lambda function handler to process.</param>
    /// <param name="context">The ILambdaContext that provides methods for logging and describing the Lambda environment.</param>
    /// <returns></returns>
    public async Task FunctionHandler(S3Event s3Event, ILambdaContext context)
    {
       foreach(var record in s3Event.Records)
        {
            var objectKey = record.S3.Object.Key;
            context.Logger.Log("Received objectkey",objectKey);
            //generate presigned url
            var presignedUrl = GeneratePresignedUrl(objectKey);
            context.Logger.Log("presigned url:", presignedUrl);
            context.Logger.Log("sending mail");
            await SendEmailAsync(objectKey,presignedUrl);
            context.Logger.Log("mail sent");
        }
    }
    private string GeneratePresignedUrl(string objectKey)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = bucketName,
            Key = objectKey,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.AddMinutes(expiryMin)
        };

        return _s3client.GetPreSignedURL(request);
    }
    private async Task SendEmailAsync(string objectKey,string presignedUrl)
    {
        var body = new StringBuilder();
        body.AppendLine("Hello,");
        body.AppendLine();
        body.AppendLine($"Your file \"{objectKey}\" is ready.");
        body.AppendLine();
        body.AppendLine($"Temporary Download Link (valid for {expiryMin} minutes):");
        body.AppendLine(presignedUrl);
        body.AppendLine();
        body.AppendLine("If the link expires, please request a new one.");
        body.AppendLine();
        body.AppendLine("Regards,");
        body.AppendLine("Secure File System");

        var sendRequest = new SendEmailRequest
        {
            Source = fromMail,
            Destination = new Destination
            {
                ToAddresses = new List<string> {toMail }
            },
            Message = new Message
            {
                Subject = new Content("Your Secure Download Link"),
                Body = new Body
                {
                    Text = new Content(body.ToString())
                }
            }
        };
        
        await _sesClient.SendEmailAsync(sendRequest);
    }
}

