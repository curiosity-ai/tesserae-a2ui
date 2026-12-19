using System;
using System.Collections.Generic;
using System.Text;
using Tesserae;
using Transpose;
using static Transpose.Core.dom;

namespace Tesserae.A2UI
{
    /// <summary>
    /// An extension catalog with one component, <c>HtmlWidget</c>: a piece of HTML, CSS and JavaScript the agent wrote, for what no catalog
    /// component draws (a custom visualisation, a small game, a calculator with its own layout), run so that it can reach nothing but what
    /// the surface hands it. A host opts in by registering it; nothing else in the package draws agent-written markup.
    /// <code>{ "id": "w", "component": "HtmlWidget", "@catalogId": "https://curiosity.ai/a2ui/catalogs/widgets/1.0",
    ///         "html": "&lt;canvas id=c&gt;&lt;/canvas&gt;&lt;script&gt;a2ui.onData(d =&gt; draw(d))&lt;/script&gt;",
    ///         "data": { "@path": "/series" }, "value": { "@path": "/picked" },
    ///         "actions": { "pick": { "event": { "name": "pick", "userMessage": "Use ${/picked/label}" } } } }</code>
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Where it runs.</b> Two frames deep. The outer one is a Tesserae <see cref="Sandbox"/> holding only the relay below, with
    /// <c>frame-src 'none'</c> in its policy; the agent's document is a <c>srcdoc</c> frame inside it, <c>sandbox="allow-scripts"</c>, under
    /// <see cref="WidgetContentSecurityPolicy"/>. Both are opaque origins: no cookies, no storage, no access to the page. No network: no fetch,
    /// no images, fonts or scripts from anywhere, no form posts, no popups. The second frame is what stops a navigation: a sandboxed frame may
    /// still send itself to another address (<c>location = ...</c>), which no policy of its own governs, but its embedder's <c>frame-src</c>
    /// does - and the embedder is the relay, not the page.
    /// </para>
    /// <para>
    /// <b>What it may do</b>, through <c>window.a2ui</c> and nothing else: read <c>data</c> (the surface's value at the path the definition
    /// binds, sent again when it changes), write <c>value</c> (one path, two-way, like any input), and run one of the <c>actions</c> the
    /// definition declares, by key, only while the person has just used the page (transient user activation, checked by the host, not by the
    /// widget) and at most every <see cref="ActionInterval"/> milliseconds. What it passes along reaches an event's context as <c>widget</c>,
    /// with every key that starts with <c>@</c> taken out, so it can never become a binding or a function call.
    /// </para>
    /// <para>
    /// <b>How it looks.</b> The theme is handed in as CSS variables (<c>--a2ui-bg</c>, <c>--a2ui-fg</c>, <c>--a2ui-accent</c> ... see
    /// <see cref="ThemeTokens"/>) and a small stylesheet that styles plain HTML with them, so a widget that sets no style already looks like the
    /// rest of the surface, light and dark; they are sent again when the theme changes.
    /// </para>
    /// </remarks>
    public static class WidgetCatalog
    {
        public const string Id = "https://curiosity.ai/a2ui/catalogs/widgets/1.0";

        /// <summary>The policy of the agent's document: inline script and style only, images from <c>data:</c> and <c>blob:</c>, no network, no frames, no forms.</summary>
        public const string WidgetContentSecurityPolicy = "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data: blob:; media-src data: blob:; frame-src 'none'; form-action 'none'; base-uri 'none';";

        /// <summary>The policy of the relay frame: its own script, and no frame of its own may go anywhere.</summary>
        public const string RelayContentSecurityPolicy = "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; frame-src 'none'; form-action 'none'; base-uri 'none';";

        /// <summary>The fewest milliseconds between two actions of one widget.</summary>
        public const int ActionInterval = 750;

        /// <summary>The longest JSON a widget may hand back as a value or an action's payload, and the longest <c>data</c> it is sent.</summary>
        public const int MaxMessageLength = 64 * 1024;

        /// <summary>The longest <c>html</c>.</summary>
        public const int MaxHtmlLength = 200 * 1024;

        /// <summary>The CSS variables a widget is given, each read from the Tesserae token after it (a token a theme does not set falls back to the value after it).</summary>
        public static readonly string[][] ThemeTokens =
        {
            new[] { "--a2ui-bg",        "--tss-default-background-color",       "#ffffff" },
            new[] { "--a2ui-fg",        "--tss-default-foreground-color",       "#1f1f1f" },
            new[] { "--a2ui-muted",     "--tss-secondary-foreground-color",     "#6b6b6b" },
            new[] { "--a2ui-border",    "--tss-default-border-color",           "#d6d6d6" },
            new[] { "--a2ui-hover",     "--tss-default-background-hover-color", "#f2f2f2" },
            new[] { "--a2ui-accent",    "--tss-primary-background-color",       "#2f6fed" },
            new[] { "--a2ui-on-accent", "--tss-primary-foreground-color",       "#ffffff" },
            new[] { "--a2ui-danger",    "--tss-danger-background-color",        "#d13438" },
            new[] { "--a2ui-success",   "--tss-success-background-color",       "#107c10" },
            new[] { "--a2ui-radius",    "--tss-border-radius-md",               "6px" },
            new[] { "--a2ui-font",      "--tss-sansserif-font-family",          "system-ui, sans-serif" },
            new[] { "--a2ui-mono",      "--tss-monospace-font-family",          "ui-monospace, monospace" },
            new[] { "--a2ui-series-1",  "--tss-chart-series-1",                 "#4e79a7" },
            new[] { "--a2ui-series-2",  "--tss-chart-series-2",                 "#f28e2b" },
            new[] { "--a2ui-series-3",  "--tss-chart-series-3",                 "#e15759" },
            new[] { "--a2ui-series-4",  "--tss-chart-series-4",                 "#76b7b2" },
            new[] { "--a2ui-series-5",  "--tss-chart-series-5",                 "#59a14f" },
            new[] { "--a2ui-series-6",  "--tss-chart-series-6",                 "#edc948" },
            new[] { "--a2ui-series-7",  "--tss-chart-series-7",                 "#b07aa1" },
            new[] { "--a2ui-series-8",  "--tss-chart-series-8",                 "#ff9da7" },
        };

        /// <summary>
        /// A catalog holding the HtmlWidget component, ready for <see cref="A2UIHost.RegisterCatalog"/>. It carries the basic catalog's functions too:
        /// a widget's <c>actions</c> are evaluated against its own catalog, and an event's <c>userMessage</c> is usually a <c>formatString</c>.
        /// </summary>
        public static Catalog Create()
        {
            var catalog = new Catalog(Id).Component("HtmlWidget", cx => new HtmlWidget(cx).Component);

            foreach (var name in BasicCatalog.Instance.FunctionNames) catalog.Function(BasicCatalog.Instance.GetFunction(name));

            return catalog;
        }

        /// <summary>Registers the extension on a host (or its private copy of the catalogs).</summary>
        public static A2UIHost AddTo(A2UIHost host) => host.RegisterCatalog(Create());

        // The relay: the outer frame's whole document. It builds the agent's frame when the host sends the document, forwards what the host
        // sends to it, and forwards to the host only what comes from that frame - sized, and nothing else. It never runs the agent's code.
        // A second load of the agent's frame is a navigation its frame-src refused (the frame now shows the browser's error page): said to the host,
        // and the frame is replaced with a line saying so. Its colour-scheme is never switched: a frame whose scheme differs from its embedder's is
        // painted on an opaque backdrop, and the base stylesheet styles its controls for both themes anyway.
        internal const string RelayHtml =
            "<!DOCTYPE html><html><head><style>html,body{margin:0;padding:0;overflow:hidden;background:transparent}iframe{border:0;display:block;width:100%}</style></head><body><script>" +
            "(function(){var inner=null,max=640;" +
            "function host(m){try{window.tssSandbox.post(m);}catch(_){}}" +
            "window.addEventListener('tss:message',function(e){var m=e.data;if(!m||typeof m!=='object')return;" +
            "if(m.t==='load'){if(inner){inner.remove();}max=(m.max|0)||640;inner=document.createElement('iframe');inner.setAttribute('sandbox','allow-scripts');inner.setAttribute('title',m.title||'');" +
            "inner.style.height=(m.h|0)+'px';var loads=0,mine=inner;inner.addEventListener('load',function(){if(++loads>1&&mine===inner){host({t:'blocked',m:'navigation away from the widget'});var n=document.createElement('p');n.textContent=m.stopped||'';n.style.cssText='margin:8px 2px;font:13px '+(m.font||'system-ui')+';color:'+(m.muted||'gray');inner.replaceWith(n);inner=null;}});inner.srcdoc=m.html;document.body.appendChild(inner);return;}" +
            "if(inner&&inner.contentWindow){inner.contentWindow.postMessage(m,'*');}});" +
            "window.addEventListener('message',function(e){if(!inner||e.source!==inner.contentWindow)return;var m=e.data;if(!m||typeof m!=='object'||typeof m.t!=='string')return;" +
            "if(m.t==='height'){var h=Math.max(16,Math.min(m.h|0,max));inner.style.height=h+'px';inner.setAttribute('scrolling',(m.h|0)>max?'yes':'no');return;}" +
            "var out={t:String(m.t).slice(0,16)};if(typeof m.k==='string')out.k=m.k.slice(0,64);if(typeof m.v==='string')out.v=m.v;if(typeof m.m==='string')out.m=m.m.slice(0,500);host(out);});" +
            "})();</script></body></html>";

        // The agent's document starts with this, after the policy: window.a2ui, the height reports and the error reports. {0} is the initial
        // state as JSON (data, value, theme). WebRTC is taken away as well as it can be, since no Content-Security-Policy covers it everywhere.
        internal const string Preamble =
            "(function(){var s={0};var cbs={data:[],value:[],theme:[]};" +
            "try{['RTCPeerConnection','webkitRTCPeerConnection','RTCDataChannel','RTCSessionDescription','RTCIceCandidate'].forEach(function(n){try{Object.defineProperty(window,n,{value:undefined,writable:false,configurable:false});}catch(_){}});}catch(_){}" +
            "function post(m){try{parent.postMessage(m,'*');}catch(_){}}" +
            "function fire(k,v){cbs[k].forEach(function(f){try{f(v);}catch(e){console.error(e);}});}" +
            "function theme(t){if(!t)return;var r=document.documentElement;for(var k in t.vars){r.style.setProperty(k,t.vars[k]);}r.classList.toggle('a2ui-dark',!!t.dark);}" +
            "var api={};" +
            "Object.defineProperty(api,'data',{get:function(){return s.data;}});" +
            "Object.defineProperty(api,'value',{get:function(){return s.value;}});" +
            "Object.defineProperty(api,'theme',{get:function(){return s.theme;}});" +
            "api.onData=function(f){cbs.data.push(f);try{f(s.data);}catch(e){console.error(e);}};" +
            "api.onValue=function(f){cbs.value.push(f);};" +
            "api.onTheme=function(f){cbs.theme.push(f);};" +
            "api.setValue=function(v){s.value=v;post({t:'value',v:JSON.stringify(v===undefined?null:v)});};" +
            "api.action=function(k,p){post({t:'action',k:String(k),v:JSON.stringify(p===undefined?null:p)});};" +
            "Object.freeze(api);Object.defineProperty(window,'a2ui',{value:api,writable:false,configurable:false});" +
            "window.addEventListener('message',function(e){if(e.source!==parent)return;var m=e.data;if(!m||typeof m!=='object')return;" +
            "if(m.t==='data'){s.data=JSON.parse(m.v);fire('data',s.data);}" +
            "else if(m.t==='value'){s.value=JSON.parse(m.v);fire('value',s.value);}" +
            "else if(m.t==='theme'){s.theme=JSON.parse(m.v);theme(s.theme);fire('theme',s.theme);}});" +
            "var last=-1,raf=0;function measure(){raf=0;var b=document.body,h=b?Math.ceil(b.getBoundingClientRect().height):0;if(h!==last){last=h;post({t:'height',h:h});}}" +
            "function schedule(){if(!raf)raf=requestAnimationFrame(measure);}" +
            "document.addEventListener('DOMContentLoaded',function(){theme(s.theme);try{new ResizeObserver(schedule).observe(document.body);}catch(_){}schedule();});" +
            "window.addEventListener('load',schedule);" +
            "window.addEventListener('error',function(e){post({t:'error',m:String(e.message||'Script error')});});" +
            "window.addEventListener('unhandledrejection',function(e){var r=e.reason;post({t:'error',m:String(r&&r.message?r.message:r)});});" +
            "document.addEventListener('securitypolicyviolation',function(e){post({t:'blocked',m:(e.violatedDirective||'')+' '+(e.blockedURI||'')});});" +
            "})();";

        // Plain HTML styled with the theme, so a widget needs no stylesheet of its own to look like the surface around it.
        internal const string BaseStyle =
            "html,body{margin:0;padding:0;background:transparent}" +
            "body{color:var(--a2ui-fg);font-family:var(--a2ui-font);font-size:14px;line-height:1.45;padding:2px}" +
            "*{box-sizing:border-box}h1,h2,h3,h4{margin:0 0 .5em;line-height:1.2}h1{font-size:1.5em}h2{font-size:1.25em}h3{font-size:1.1em}p{margin:0 0 .6em}" +
            "a{color:var(--a2ui-accent)}small,.muted{color:var(--a2ui-muted)}code,pre,kbd{font-family:var(--a2ui-mono);font-size:.92em}" +
            "button{font:inherit;color:var(--a2ui-fg);background:var(--a2ui-bg);border:1px solid var(--a2ui-border);border-radius:var(--a2ui-radius);padding:5px 12px;cursor:pointer}" +
            "button:hover{background:var(--a2ui-hover)}button.primary,button[data-primary]{background:var(--a2ui-accent);color:var(--a2ui-on-accent);border-color:var(--a2ui-accent)}" +
            "button:disabled{opacity:.5;cursor:default}button:focus-visible,input:focus-visible,select:focus-visible,textarea:focus-visible{outline:2px solid var(--a2ui-accent);outline-offset:1px}" +
            "input,select,textarea{font:inherit;color:var(--a2ui-fg);background:var(--a2ui-bg);border:1px solid var(--a2ui-border);border-radius:var(--a2ui-radius);padding:5px 8px}" +
            "input[type=range],input[type=checkbox],input[type=radio]{accent-color:var(--a2ui-accent);padding:0}" +
            "table{border-collapse:collapse;width:100%}th,td{text-align:left;padding:6px 8px;border-bottom:1px solid var(--a2ui-border)}th{font-weight:600;color:var(--a2ui-muted)}" +
            "hr{border:0;border-top:1px solid var(--a2ui-border);margin:10px 0}svg{max-width:100%}canvas{max-width:100%}";
    }

    /// <summary>One <c>HtmlWidget</c>: its frames, and the messages between them and the surface. See <see cref="WidgetCatalog"/>.</summary>
    internal sealed class HtmlWidget
    {
        private readonly ComponentContext _cx;
        private readonly Sandbox          _frame;
        private string                    _html;
        private bool                      _loaded;
        private string                    _data       = "null";
        private string                    _value      = "null";
        private string                    _lastWritten;
        private double                    _lastAction;

        public IComponent Component => _frame;

        public HtmlWidget(ComponentContext cx)
        {
            _cx = cx;

            var height = Clamp(cx.Num("height", 160), 16, 2000);
            var max    = Clamp(cx.Num("maxHeight", Math.Max(640, height)), height, 2000);

            _frame = new Sandbox(WidgetCatalog.RelayHtml)
               .AllowForms(false)
               .ContentSecurityPolicy(WidgetCatalog.RelayContentSecurityPolicy)
               .FitHeightToContent()
               .Scrolling(false)
               .OnMessage(OnMessage)
               .OnError(e => cx.Report("WIDGET_ERROR", "HtmlWidget '" + cx.Id + "': " + e.Message))
               .OnLoaded(_ => { _loaded = true; Load(); });

            _frame.Width(100.percent()).Height(((int)height).px()).MaxHeight(((int)max).px());
            _frame.IFrameElement.style.display = "block";
            _frame.IFrameElement.setAttribute("title", cx.Literal("title", null) ?? "Widget");
            _frame.IFrameElement.setAttribute("data-a2ui-widget", cx.Id);

            _maxHeight = (int)max;
            _height    = (int)height;

            cx.BindString("html", h =>
            {
                h = h ?? "";

                if (h.Length > WidgetCatalog.MaxHtmlLength)
                {
                    cx.Report("LIMIT_EXCEEDED", "HtmlWidget '" + cx.Id + "': its html is longer than " + WidgetCatalog.MaxHtmlLength + " characters and is not drawn");
                    h = "";
                }

                if (h == _html) return;

                _html = h;
                Load();
            });

            cx.Bind("data", v =>
            {
                var json = Bounded(v, "data");

                if (json == _data) return;

                _data = json;
                Post("data", json);
            });

            cx.Bind("value", v =>
            {
                var json = (v ?? JsonValue.Null).ToJson();

                _value = json;

                //What the widget wrote itself comes back through the binding; it already has it.
                if (json == _lastWritten) return;

                Post("value", json);
            });

            Tesserae.UI.Theme.OnThemeChanged += SendTheme;
            cx.Owned.Add(() => Tesserae.UI.Theme.OnThemeChanged -= SendTheme);
        }

        private readonly int _maxHeight;
        private readonly int _height;

        private static double Clamp(double v, double min, double max) => v < min ? min : (v > max ? max : v);

        private string Bounded(JsonValue v, string prop)
        {
            var json = (v ?? JsonValue.Null).ToJson();

            if (json.Length <= WidgetCatalog.MaxMessageLength) return json;

            _cx.Report("LIMIT_EXCEEDED", "HtmlWidget '" + _cx.Id + "': its " + prop + " is longer than " + WidgetCatalog.MaxMessageLength + " characters and is not sent");

            return "null";
        }

        // ---------------------------------------------------------------- host -> widget

        private void Load()
        {
            if (!_loaded || _html is null) return;

            var state = "{\"data\":" + _data + ",\"value\":" + _value + ",\"theme\":" + ThemeJson() + "}";
            var doc   = new StringBuilder()
               .Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\">")
               .Append("<meta http-equiv=\"Content-Security-Policy\" content=\"").Append(WidgetCatalog.WidgetContentSecurityPolicy).Append("\">")
               .Append("<script>").Append(WidgetCatalog.Preamble.Replace("{0}", ForScript(state))).Append("</script>")
               .Append("<style>").Append(WidgetCatalog.BaseStyle).Append("</style>")
               .Append("</head><body>")
               .Append(_html)
               .Append("</body></html>")
               .ToString();

            var style = window.getComputedStyle(document.body);
            var font  = (style.getPropertyValue("--tss-sansserif-font-family") ?? "").Trim();
            var muted = (style.getPropertyValue("--tss-secondary-foreground-color") ?? "").Trim();

            _frame.PostMessage(Script.Write<object>("({ t: 'load', html: {0}, h: {1}, max: {2}, title: {3}, stopped: {4}, font: {5}, muted: {6} })",
                doc, _height, _maxHeight, _cx.Literal("title", null) ?? "Widget", "This widget tried to open another page and was stopped.", font, muted));
        }

        private void Post(string kind, string json)
        {
            if (!_loaded) return;

            _frame.PostMessage(Script.Write<object>("({ t: {0}, v: {1} })", kind, json));
        }

        private void SendTheme() => Post("theme", ThemeJson());

        /// <summary>The theme's tokens where the widget is drawn, resolved, as <c>{ vars: { "--a2ui-bg": "...", ... }, dark: bool }</c>.</summary>
        private string ThemeJson()
        {
            var vars  = JsonValue.NewObject();
            var style = window.getComputedStyle(document.body);

            foreach (var token in WidgetCatalog.ThemeTokens)
            {
                var value = (style.getPropertyValue(token[1]) ?? "").Trim();

                //A value that is still a reference would mean nothing in the widget's document, which has none of the page's variables.
                if (value.Length == 0 || value.Contains("var(")) value = token[2];

                vars.Set(token[0], JsonValue.String(value));
            }

            return JsonValue.NewObject().Set("vars", vars).Set("dark", JsonValue.Bool(Tesserae.UI.Theme.IsDark)).ToJson();
        }

        // Inside a <script>: a "</script>" in a string, or a line separator, would end or break it.
        private static string ForScript(string json) => json.Replace("<", "\\u003c").Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029");

        // ---------------------------------------------------------------- widget -> host

        private void OnMessage(object message)
        {
            var kind = Script.Write<string>("(({0} && typeof {0}.t === 'string') ? {0}.t : '')", message);
            var key  = Script.Write<string>("(({0} && typeof {0}.k === 'string') ? {0}.k : null)", message);
            var text = Script.Write<string>("(({0} && typeof {0}.v === 'string') ? {0}.v : null)", message);
            var said = Script.Write<string>("(({0} && typeof {0}.m === 'string') ? {0}.m : '')", message);

            switch (kind)
            {
                case "value":   OnValue(text);      break;
                case "action":  OnAction(key, text); break;
                case "error":   _cx.Report("WIDGET_ERROR", "HtmlWidget '" + _cx.Id + "': " + said); break;
                case "blocked": _cx.Report("WIDGET_BLOCKED", "HtmlWidget '" + _cx.Id + "' tried to reach what it may not: " + said); break;
            }
        }

        private JsonValue Parse(string text, string what)
        {
            if (text is null) return JsonValue.Null;

            if (text.Length > WidgetCatalog.MaxMessageLength)
            {
                _cx.Report("LIMIT_EXCEEDED", "HtmlWidget '" + _cx.Id + "': the " + what + " it sent is longer than " + WidgetCatalog.MaxMessageLength + " characters and is ignored");
                return null;
            }

            if (!JsonValue.TryParse(text, out var parsed, out var error))
            {
                _cx.Report("WIDGET_ERROR", "HtmlWidget '" + _cx.Id + "': the " + what + " it sent is not JSON: " + error);
                return null;
            }

            return WithoutExpressions(parsed);
        }

        private void OnValue(string text)
        {
            var value = Parse(text, "value");

            if (value is null) return;

            if (_cx.BoundPath("value") is null)
            {
                _cx.Report("WIDGET_ERROR", "HtmlWidget '" + _cx.Id + "' set a value, but its value is not bound to a path");
                return;
            }

            _lastWritten = value.ToJson();
            _cx.WriteBack("value", value);
        }

        private void OnAction(string key, string text)
        {
            var actions = _cx.Prop("actions");
            var action  = actions is object && actions.IsObject && key is object ? actions.Get(key) : null;

            if (action is null || !action.IsObject)
            {
                _cx.Report("WIDGET_ERROR", "HtmlWidget '" + _cx.Id + "' ran the action '" + key + "', which its definition does not declare");
                return;
            }

            //Asked of the browser here, not of the widget: a click inside the widget activates this page too, and a script on its own does not.
            if (!Script.Write<bool>("!!(navigator.userActivation && navigator.userActivation.isActive)"))
            {
                _cx.Report("WIDGET_BLOCKED", "HtmlWidget '" + _cx.Id + "' ran the action '" + key + "' without the person using it, and it was not run");
                return;
            }

            var now = Script.Write<double>("Date.now()");

            if (now - _lastAction < WidgetCatalog.ActionInterval) return;

            _lastAction = now;

            var payload = Parse(text, "action payload");

            if (payload is null) return;

            var run = action.Clone();
            var evt = run.Get("event");

            if (evt is object && evt.IsObject)
            {
                var context = evt.Get("context");

                context = context is object && context.IsObject ? context : JsonValue.NewObject();
                context.Set("widget", payload);
                evt.Set("context", context);
            }

            _cx.RunAction(run);
        }

        /// <summary>What a widget sends, with every key that starts with <c>@</c> taken out, so the surface never reads it as a binding or a call.</summary>
        internal static JsonValue WithoutExpressions(JsonValue v)
        {
            if (v is null) return JsonValue.Null;

            if (v.IsArray)
            {
                var array = JsonValue.NewArray();
                foreach (var item in v.Items) array.Add(WithoutExpressions(item));
                return array;
            }

            if (!v.IsObject) return v;

            var obj = JsonValue.NewObject();

            foreach (var key in v.Keys)
            {
                if (key.StartsWith("@")) continue;

                obj.Set(key, WithoutExpressions(v.Get(key)));
            }

            return obj;
        }
    }
}
