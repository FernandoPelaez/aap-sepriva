using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.StepFunctions;
using Amazon.StepFunctions.Model;
using Microsoft.Extensions.Configuration;
using Sepriva.Application.Configuracion;

namespace Sepriva.Infrastructure.Aws;

public sealed class RespaldosAws(IConfiguration config) : IRespaldos, IDisposable
{
    private readonly string? arn = config["Respaldos:Maquina"];
    private readonly string? bucket = config["Respaldos:Bucket"];
    private readonly string? region = config["Respaldos:Region"];
    private AmazonStepFunctionsClient? workflow;
    private AmazonS3Client? s3;

    private AmazonStepFunctionsClient Cliente()
    {
        if (string.IsNullOrWhiteSpace(arn) || string.IsNullOrWhiteSpace(bucket) || string.IsNullOrWhiteSpace(region))
            throw new ReglaException("Los respaldos de AWS aún no están configurados.", 503);

        return workflow ??= new AmazonStepFunctionsClient(RegionEndpoint.GetBySystemName(region));
    }

    public async Task<List<Respaldo>> Listar(CancellationToken ct)
    {
        var result = await Cliente().ListExecutionsAsync(new ListExecutionsRequest
        {
            StateMachineArn = arn, MaxResults = 100
        }, ct);
        return (result.Executions ?? []).Where(e => Guid.TryParseExact(e.Name, "N", out _))
            .Select(e => new Respaldo(e.Name, e.Status.Value, e.StartDate)).ToList();
    }

    public async Task Iniciar(string id, CancellationToken ct)
    {
        await Cliente().StartExecutionAsync(new StartExecutionRequest
        {
            StateMachineArn = arn, Name = id, Input = System.Text.Json.JsonSerializer.Serialize(new { id })
        }, ct);
    }

    public async Task<Stream> Descargar(string id, CancellationToken ct)
    {
        var result = await Cliente().DescribeExecutionAsync(new DescribeExecutionRequest
        {
            ExecutionArn = arn!.Replace(":stateMachine:", ":execution:") + ":" + id
        }, ct);
        if (result.StateMachineArn != arn || result.Name != id || result.Status != ExecutionStatus.SUCCEEDED)
            throw ReglaException.Conflicto("El respaldo no está disponible.");

        s3 ??= new AmazonS3Client(RegionEndpoint.GetBySystemName(region));
        var obj = await s3.GetObjectAsync(new GetObjectRequest
        {
            BucketName = bucket, Key = $"sepriva/{id}.dump"
        }, ct);
        if (obj.ServerSideEncryptionMethod != ServerSideEncryptionMethod.AWSKMS)
        {
            obj.Dispose();
            throw new ReglaException("El objeto no tiene el cifrado requerido.", 503);
        }
        return obj.ResponseStream;
    }

    public void Dispose()
    {
        workflow?.Dispose();
        s3?.Dispose();
    }
}
