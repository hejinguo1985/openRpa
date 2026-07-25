using Newtonsoft.Json.Linq;
using OpenRPA.Views;
using System;
using System.Activities.Hosting;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management.Instrumentation;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.CodeAnalysis;
using OpenTelemetry.Logs;
using System.Diagnostics.Metrics;

namespace OpenRPA.Interfaces
{
    //public static partial class LoggerExtensions
    //{
    //    [LoggerMessage(
    //    Level = LogLevel.Critical,
    //    Message = "Could not open socket to `{e}`")]
    //    static partial void SocketError(this ILogger<Tracing> logger, LoggerEntry e);

    //    [LoggerMessage(Level = LogLevel.Critical)]
    //    static partial void Critical(this ILogger<Tracing> logger, [LogProperties()] in LoggerEntry e);
    //    [LoggerMessage(Level = LogLevel.Error)]
    //    static partial void Error(this ILogger<Tracing> logger, [LogProperties()] in LoggerEntry e);
    //    [LoggerMessage(Level = LogLevel.Warning)]
    //    static partial void Warning(this ILogger<Tracing> logger, [LogProperties()] in LoggerEntry e);
    //    [LoggerMessage(Level = LogLevel.Debug)]
    //    static partial void Debug(this ILogger<Tracing> logger, [LogProperties()] in LoggerEntry e);
    //    [LoggerMessage(Level = LogLevel.Trace)]
    //    static partial void Trace(this ILogger<Tracing> logger, [LogProperties()] in LoggerEntry e);
    //}
    public class LoggerEntry
    {
        private static readonly Lazy<Tuple<string, string>> HostInfo = new Lazy<Tuple<string, string>>(() =>
        {
            var host = Environment.MachineName.ToLowerInvariant();
            try
            {
                return Tuple.Create(host, System.Net.Dns.GetHostEntry(Environment.MachineName).HostName.ToLowerInvariant());
            }
            catch
            {
                return Tuple.Create(host, host);
            }
        });

        public LoggerEntry(string message)
        {
            this.message = message;
            this.project = null;
            this.workflow = null;
            ofid = Config.local.openflow_uniqueid;
            host = HostInfo.Value.Item1;
            fqdn = HostInfo.Value.Item2;
        }
        public LoggerEntry(string message, IProject project, IWorkflow workflow)
        {
            this.message = message;
            this.project = null;
            if (project != null) this.project = project.name;
            this.workflow = null;
            if (workflow != null) this.workflow = workflow.name;
            ofid = Config.local.openflow_uniqueid;
            host = HostInfo.Value.Item1;
            fqdn = HostInfo.Value.Item2;
        }
        public string message { get; set; }
        public string project{ get; set; }
        public string workflow { get; set; }
        public string ofid { get; set; }
        public string fqdn { get; set; }
        public string host { get; set; }
        public void Critical() { Log(LogLevel.Critical); }
        public void Error() { Log(LogLevel.Error); }
        public void Warning() { Log(LogLevel.Warning); }
        public void Information() { Log(LogLevel.Information); }
        public void Debug() { Log(LogLevel.Debug); }
        public void Trace() { Log(LogLevel.Trace); }
        public void Log(LogLevel logLevel)
        {
            message = message.Replace("{", "(").Replace("}", ")");
            if (!string.IsNullOrEmpty(project) && !string.IsNullOrEmpty(workflow))
            {
                RobotInstance.LocalLogProvider?.Log(logLevel, "[{project}][{workflow}] " + message, project, workflow);
            }
            else
            {
                RobotInstance.LocalLogProvider?.Log(logLevel, message);
            }
        }
    }
    public class Tracing : TraceListener, System.ComponentModel.INotifyPropertyChanged //, ILogEventSink
    {
        // private int maxLines = 20;
        private string _TraceMessages = "";
        private string _OutputMessages = "";
        private int _uiNotifyScheduled;
        private bool _traceDirty;
        private bool _outputDirty;
        public string TraceMessages
        {
            get
            {
                return _TraceMessages;
            }
            set
            {
                _TraceMessages = value;
                TrimTraceMessages();
                _traceDirty = true;
                ScheduleUiNotify();
            }
        }
        public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType eventType, int id)
        {
            base.TraceEvent(eventCache, source, eventType, id);
        }
        public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType eventType, int id, string format, params object[] args)
        {
            base.TraceEvent(eventCache, source, eventType, id, format, args);
        }
        public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType eventType, int id, string message)
        {
            base.TraceEvent(eventCache, source, eventType, id, message);
        }
        public IWorkflowInstance workflowInstance { get; set; }
        public string OutputMessages
        {
            get
            {
                return _OutputMessages;
            }
            set
            {
                _OutputMessages = value;
                TrimOutputMessages();
                _outputDirty = true;
                ScheduleUiNotify();
            }
        }
        public override void Write(object o)
        {
            if (o != null) Write(o.ToString());
        }
        public override void Write(object o, string category)
        {
            if (o != null) Write(o.ToString(), category);
        }
        public override void WriteLine(object o)
        {
            if (o != null) WriteLine(o.ToString());
        }
        public override void WriteLine(object o, string category)
        {
            if (o != null) WriteLine(o.ToString(), category);
        }
        public override void Write(string message)
        {
            Write(message, "Output");
        }
        public override void WriteLine(string message)
        {
            WriteLine(message, "Output");
        }
        public override void Write(string message, string category)
        {
            WriteLine(message);
        }
        private static string logpath = "";
        public static ThreadLocal<string> InstanceId = new ThreadLocal<string>();
        public override void WriteLine(string message, string category)
        {
            try
            {
                if (string.IsNullOrEmpty(logpath))
                {
                    logpath = Extensions.ProjectsDirectory;
                }
                try
                {
                    IProject project = null;
                    IWorkflow workflow = null;
                    if (InstanceId.IsValueCreated)
                    {
                        var i = WorkflowInstance.Instances.Where(x => x.InstanceId == InstanceId.Value).LastOrDefault();
                        // message = "[" + Thread.CurrentThread.ManagedThreadId + "][" + InstanceId.Value + "]" + message;
                        workflow = i?.Workflow;
                        project = i?.Workflow?.Project();
                    }
                    
                    // if (i.console == null) i.console = new List<WorkflowConsoleLog>();
                    int lvl = 7;
                    if (category == "Error")
                    {
                        lvl = 0;
                        (new LoggerEntry(message, project, workflow)).Error();
                    }
                    else if (category == "Warning")
                    {
                        lvl = 1;
                        (new LoggerEntry(message, project, workflow)).Warning();
                    }
                    else if (category == "Output" || category == "Information" || category == "")
                    {
                        lvl = 2;
                        (new LoggerEntry(message, project, workflow)).Information();
                    }
                    else if (category == "Debug")
                    {
                        lvl = 3;
                        (new LoggerEntry(message, project, workflow)).Debug();
                    }
                    else if (category == "Verbose")
                    {
                        lvl = 4;
                        (new LoggerEntry(message, project, workflow)).Trace();
                    }
                    else if (category == "network")
                    {
                        (new LoggerEntry(message, project, workflow)).Trace();
                    }
                    else
                    {
                        (new LoggerEntry(message, project, workflow)).Trace();
                    }

                    if (InstanceId.IsValueCreated)
                    {
                        var i = WorkflowInstance.Instances.Where(x => x.InstanceId == InstanceId.Value).LastOrDefault();
                        // message = "[" + Thread.CurrentThread.ManagedThreadId + "][" + InstanceId.Value + "]" + message;
                        if (i != null && i.Workflow != null && project != null && category != "Network")
                        {
                            if ((i.Workflow.save_output || project.save_output) && !Config.local.skip_online_state)
                            {
                                var msg = new WorkflowConsoleLog() { msg = message, lvl = lvl };
                                if (Monitor.TryEnter(i, 1000))
                                {
                                    try
                                    {
                                        if (i.console == null) i.console = new List<WorkflowConsoleLog>();
                                        i.console.Insert(0, msg);
                                        i.isDirty = true;
                                    }
                                    finally
                                    {
                                        Monitor.Exit(i);
                                    }
                                }
                            }
                            if ((i.Workflow.send_output || project.send_output) && !string.IsNullOrEmpty(i.queuename) && !string.IsNullOrEmpty(i.correlationId))
                            {
                                try
                                {
                                    mq.RobotOutputCommand command = new mq.RobotOutputCommand();
                                    command.command = "output";
                                    command.level = lvl;
                                    command.workflowid = i.WorkflowId;
                                    command.data = message;
                                    global.webSocketClient.QueueMessage(i.queuename, command, null, i.correlationId, 0, true, i.TraceId, i.SpanId);
                                }
                                catch (Exception)
                                {
                                }
                            }
                            //message = "[" + i.queuename + "]" + message;
                            //message = "[" + Thread.CurrentThread.ManagedThreadId + "][" + InstanceId.Value + "]" + message;
                        }
                        else
                        {
                            //message = "[" + Thread.CurrentThread.ManagedThreadId + "][" + InstanceId.Value + "]" + message;
                        }
                    }
                    else
                    {
                        //message = "[" + Thread.CurrentThread.ManagedThreadId + "][null]" + message;
                    }
                }
                catch (Exception)
                {
                }

                if (category == "Tracing") return;
                DateTime dt = DateTime.Now;
                if (category == "Output")
                {
                    _OutputMessages = _OutputMessages.Insert(0, string.Format(@"[{0:HH\:mm\:ss\.fff}][{1}] {2}" + Environment.NewLine, dt, category, message));
                    TrimOutputMessages();
                    _outputDirty = true;
                }
                if (category == "Output" && !Config.local.log_output) return;
                _TraceMessages = _TraceMessages.Insert(0, string.Format(@"[{0:HH\:mm\:ss\.fff}][{1}] {2}" + Environment.NewLine, dt, category, message));
                TrimTraceMessages();
                _traceDirty = true;
                ScheduleUiNotify();
            }
            catch (Exception)
            {
            }
        }
        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        public DateTime lastEvent = DateTime.Now;
        private void TrimTraceMessages()
        {
            var max = Config.local.max_trace_lines;
            if (max <= 0) return;
            var lines = _TraceMessages.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            int count = lines.Length;
            if (count <= max) return;
            var list = lines.ToList();
            list.RemoveRange(max - 10, (count - max) + 10);
            _TraceMessages = string.Join(Environment.NewLine, list);
        }
        private void TrimOutputMessages()
        {
            var max = Config.local.max_output_lines;
            if (max <= 0) return;
            var lines = _OutputMessages.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            int count = lines.Length;
            if (count <= max) return;
            var list = lines.ToList();
            list.RemoveRange(max - 10, (count - max) + 10);
            _OutputMessages = string.Join(Environment.NewLine, list);
        }
        private void ScheduleUiNotify()
        {
            if (Interlocked.CompareExchange(ref _uiNotifyScheduled, 1, 0) != 0) return;
            Task.Delay(150).ContinueWith(_ =>
            {
                try
                {
                    var dispatcher = System.Windows.Application.Current?.Dispatcher;
                    if (dispatcher == null || dispatcher.HasShutdownStarted)
                    {
                        FlushPropertyChangedOnCaller();
                        return;
                    }
                    dispatcher.BeginInvoke(new Action(FlushPropertyChangedOnCaller), System.Windows.Threading.DispatcherPriority.Background);
                }
                catch
                {
                    Interlocked.Exchange(ref _uiNotifyScheduled, 0);
                }
            });
        }
        private void FlushPropertyChangedOnCaller()
        {
            try
            {
                var raiseTrace = _traceDirty;
                var raiseOutput = _outputDirty;
                _traceDirty = false;
                _outputDirty = false;
                Interlocked.Exchange(ref _uiNotifyScheduled, 0);
                if (raiseTrace)
                {
                    PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs("Trace"));
                    PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs("TraceMessages"));
                }
                if (raiseOutput)
                {
                    PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs("OutputMessages"));
                }
                // Another write may have arrived while we were raising; schedule again if needed.
                if (_traceDirty || _outputDirty) ScheduleUiNotify();
            }
            catch
            {
                Interlocked.Exchange(ref _uiNotifyScheduled, 0);
            }
        }
        protected virtual void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e == null) return;
            if (e.PropertyName == "OutputMessages") _outputDirty = true;
            else _traceDirty = true;
            ScheduleUiNotify();
        }
        public IFormatProvider formatProvider { get; set; }
    }
}
