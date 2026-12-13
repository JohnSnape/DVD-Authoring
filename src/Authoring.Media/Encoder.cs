namespace Authoring.Media;

public sealed record EncodeProgress(string Job, int Number, int Count, double Fraction);

public static class Encoder
{
    public static async Task RunAsync(Ffmpeg ffmpeg, EncodePlan plan, string folder,
        IProgress<EncodeProgress>? progress = null, CancellationToken cancel = default)
    {
        folder = Path.GetFullPath(folder);
        Directory.CreateDirectory(folder);

        for (var i = 0; i < plan.Jobs.Count; i++)
        {
            var job = plan.Jobs[i];
            var output = Path.Combine(folder, job.FileName);
            if (File.Exists(output))
            {
                progress?.Report(new(job.Name, i + 1, plan.Jobs.Count, 1));
                continue;
            }

            // Encode to a temporary name so a cancelled job is never mistaken for a finished one.
            var partial = output + ".part";
            var passLog = output + ".passlog";
            try
            {
                for (var pass = 0; pass < job.Passes.Count; pass++)
                {
                    var arguments = job.Passes[pass].Select(a => a switch
                    {
                        EncodeJob.Output => partial,
                        EncodeJob.PassLog => passLog,
                        _ => a,
                    });
                    var done = pass;
                    var seconds = new Relay(s => progress?.Report(new(job.Name, i + 1, plan.Jobs.Count,
                        (done + Math.Clamp(s / Math.Max(job.Seconds, 0.001), 0, 1)) / job.Passes.Count)));
                    await ffmpeg.RunAsync(arguments, seconds, cancel);
                }
                File.Move(partial, output, overwrite: true);
            }
            finally
            {
                File.Delete(partial);
                foreach (var log in Directory.GetFiles(folder, job.FileName + ".passlog*")) File.Delete(log);
            }
        }
    }

    private sealed class Relay(Action<double> report) : IProgress<double>
    {
        public void Report(double value) => report(value);
    }
}
