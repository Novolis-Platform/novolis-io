using System.Collections.Concurrent;
using System.Diagnostics;

namespace Novolis.IO.Processes;

/// <summary>Runs a bounded number of process jobs concurrently.</summary>
public sealed class ProcessJobQueue
{
    readonly object _gate = new();
    readonly Queue<(ProcessJob Job, ProcessJobSpec Spec)> _pending = new();
    readonly HashSet<Guid> _running = [];
    int _maxParallel = 2;
    bool _pumpScheduled;

    /// <summary>Jobs (newest first).</summary>
    public ConcurrentQueue<ProcessJob> Jobs { get; } = new();

    /// <summary>Maximum concurrent processes (1–32).</summary>
    public int MaxParallel
    {
        get { lock (_gate) return _maxParallel; }
        set
        {
            lock (_gate)
                _maxParallel = Math.Clamp(value, 1, 32);
            SchedulePump();
        }
    }

    /// <summary>Raised when queue state changes.</summary>
    public event Action? Changed;

    /// <summary>Enqueues a job.</summary>
    public ProcessJob Enqueue(ProcessJobSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        var job = new ProcessJob { Title = string.IsNullOrWhiteSpace(spec.Title) ? spec.FileName : spec.Title! };
        Jobs.Enqueue(job);
        lock (_gate)
            _pending.Enqueue((job, spec));
        SchedulePump();
        Changed?.Invoke();
        return job;
    }

    /// <summary>Cancels a job and kills its process tree if running.</summary>
    public void Cancel(ProcessJob job)
    {
        ArgumentNullException.ThrowIfNull(job);
        if (!job.CanCancel)
            return;
        try { job.Cancellation.Cancel(); } catch { /* ignore */ }

        lock (_gate)
            RemovePendingJob(job);

        if (job.Process is { HasExited: false } proc)
            ProcessTree.Kill(proc.Id);

        Changed?.Invoke();
        SchedulePump();
    }

    void SchedulePump()
    {
        lock (_gate)
        {
            if (_pumpScheduled)
                return;
            _pumpScheduled = true;
        }

        _ = Task.Run(PumpAsync);
    }

    async Task PumpAsync()
    {
        try
        {
            while (true)
            {
                (ProcessJob Job, ProcessJobSpec Spec)? next = null;
                lock (_gate)
                {
                    if (_pending.Count == 0 || _running.Count >= _maxParallel)
                    {
                        _pumpScheduled = false;
                        return;
                    }

                    next = _pending.Dequeue();
                    _running.Add(next.Value.Job.Id);
                }

                Changed?.Invoke();
                _ = RunOneAsync(next.Value.Job, next.Value.Spec);
            }
        }
        catch
        {
            lock (_gate)
                _pumpScheduled = false;
            throw;
        }
    }

    void RemovePendingJob(ProcessJob job)
    {
        var kept = new Queue<(ProcessJob, ProcessJobSpec)>();
        while (_pending.Count > 0)
        {
            var item = _pending.Dequeue();
            if (item.Job.Id == job.Id)
            {
                job.Status = ProcessJobStatus.Cancelled;
                job.Detail = "Cancelled before start.";
                continue;
            }

            kept.Enqueue(item);
        }

        while (kept.Count > 0)
            _pending.Enqueue(kept.Dequeue());
    }

    async Task RunOneAsync(ProcessJob job, ProcessJobSpec spec)
    {
        MarkRunning(job);
        try
        {
            await ExecuteJobProcessAsync(job, spec).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            HandleCancelledJob(job);
        }
        catch (Exception ex)
        {
            job.Status = ProcessJobStatus.Failed;
            job.Detail = ex.Message;
        }
        finally
        {
            CompleteJob(job);
        }
    }

    void MarkRunning(ProcessJob job)
    {
        job.Status = ProcessJobStatus.Running;
        job.Detail = "Starting...";
        Changed?.Invoke();
    }

    static async Task ExecuteJobProcessAsync(ProcessJob job, ProcessJobSpec spec)
    {
        using var process = Process.Start(CreateStartInfo(spec))
            ?? throw new InvalidOperationException("Could not start process.");
        job.Process = process;
        await process.WaitForExitAsync(job.Cancellation.Token).ConfigureAwait(false);
        job.ExitCode = process.ExitCode;
        job.Status = process.ExitCode == 0 ? ProcessJobStatus.Succeeded : ProcessJobStatus.Failed;
        job.Detail = process.ExitCode == 0 ? "Succeeded." : $"Exit code {process.ExitCode}.";
    }

    static ProcessStartInfo CreateStartInfo(ProcessJobSpec spec)
    {
        var psi = new ProcessStartInfo
        {
            FileName = spec.FileName,
            WorkingDirectory = spec.WorkingDirectory ?? Environment.CurrentDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        foreach (var arg in spec.Arguments)
            psi.ArgumentList.Add(arg);
        return psi;
    }

    static void HandleCancelledJob(ProcessJob job)
    {
        if (job.Process is { HasExited: false } p)
            ProcessTree.Kill(p.Id);
        job.Status = ProcessJobStatus.Cancelled;
        job.Detail = "Cancelled.";
    }

    void CompleteJob(ProcessJob job)
    {
        lock (_gate)
            _running.Remove(job.Id);
        Changed?.Invoke();
        SchedulePump();
    }
}
