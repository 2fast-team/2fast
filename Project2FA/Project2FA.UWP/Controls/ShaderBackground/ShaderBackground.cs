using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Microsoft.Graphics.Canvas.UI;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Markup;

namespace DevWinUI
{
    [ContentProperty(Name = nameof(Renderers))]
    public partial class ShaderBackground : Control, IDisposable
    {
        private const string PART_CanvasHost = "PART_CanvasHost";
        private Grid? canvasHost;
        private CanvasAnimatedControl? canvas;

        public event EventHandler<CanvasAnimatedUpdateEventArgs> Update;
        public event EventHandler<CanvasAnimatedDrawEventArgs> Draw;
        public event EventHandler<CanvasCreateResourcesEventArgs> CreateResources;

        private readonly EdgeFadeMaskRenderer _edgeFadeMaskRenderer = new();
        private bool _disposed;
        public ObservableCollection<RendererBase> Renderers { get; }
            = new ObservableCollection<RendererBase>();
        public ShaderBackground()
        {
            DefaultStyleKey = typeof(ShaderBackground);

            Renderers.CollectionChanged += OnRenderersChanged;
        }
        private void OnRenderersChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
                foreach (RendererBase r in e.NewItems)
                { }

            if (e.OldItems != null)
                foreach (RendererBase r in e.OldItems)
                    r.Dispose();
        }
        protected override void OnApplyTemplate()
        {
            TearDownCanvas();
            base.OnApplyTemplate();

            canvasHost = GetTemplateChild(PART_CanvasHost) as Grid
                ?? throw new InvalidOperationException($"The control template must contain a Grid named {PART_CanvasHost}.");

            Loaded -= OnLoaded;
            Loaded += OnLoaded;
            Unloaded -= OnUnloaded;
            Unloaded += OnUnloaded;

            EnsureCanvas();

            foreach (var item in Renderers)
            {
                item.OnApplyTemplate();
            }
        }

        private void OnLoaded(object sender, Windows.UI.Xaml.RoutedEventArgs e)
        {
            EnsureCanvas();
        }

        private void OnUnloaded(object sender, Windows.UI.Xaml.RoutedEventArgs e)
        {
            TearDownCanvas();
        }

        private void EnsureCanvas()
        {
            if (canvas != null)
            {
                return;
            }

            if (canvasHost == null)
            {
                throw new InvalidOperationException("The control template has not been applied.");
            }

            canvas = new CanvasAnimatedControl
            {
                HorizontalAlignment = Windows.UI.Xaml.HorizontalAlignment.Stretch,
                VerticalAlignment = Windows.UI.Xaml.VerticalAlignment.Stretch
            };
            canvas.CreateResources += OnCreateResources;
            canvas.Draw += OnDraw;
            canvas.Update += OnUpdate;
            canvasHost.Children.Add(canvas);
        }

        private void TearDownCanvas()
        {
            var oldCanvas = canvas;
            if (oldCanvas != null)
            {
                oldCanvas.CreateResources -= OnCreateResources;
                oldCanvas.Draw -= OnDraw;
                oldCanvas.Update -= OnUpdate;
                oldCanvas.Paused = true;
            }

            foreach (var item in Renderers)
            {
                item.Dispose();
            }
            _edgeFadeMaskRenderer.Dispose();

            if (oldCanvas != null)
            {
                canvas = null;
                oldCanvas.RemoveFromVisualTree();
            }
        }
        private void OnUpdate(ICanvasAnimatedControl sender, CanvasAnimatedUpdateEventArgs args)
        {
            Update?.Invoke(sender, args);

            TimeSpan elapsedTime = args.Timing.ElapsedTime;

            foreach (var item in Renderers)
            {
                item.Update(sender, args);
            }

            if (isEdgeFeatheringEnabled)
            {
                _edgeFadeMaskRenderer.Update(sender, (float)sender.Size.Width, (float)sender.Size.Height, edgeFeatheringLeft, edgeFeatheringTop, edgeFeatheringRight, edgeFeatheringBottom);
            }
        }

        private void OnDraw(ICanvasAnimatedControl sender, CanvasAnimatedDrawEventArgs args)
        {
            Draw?.Invoke(sender, args);

            var ds = args.DrawingSession;

            if (isEdgeFeatheringEnabled && _edgeFadeMaskRenderer.Brush != null)
            {
                using (ds.CreateLayer(_edgeFadeMaskRenderer.Brush))
                {
                    foreach (var item in Renderers)
                    {
                        item.Draw(sender, args);
                    }
                }
            }
            else
            {
                foreach (var item in Renderers)
                {
                    item.Draw(sender, args);
                }
            }
        }

        private void OnCreateResources(CanvasAnimatedControl sender, CanvasCreateResourcesEventArgs args)
        {
            CreateResources?.Invoke(sender, args);
            foreach (var item in Renderers)
            {
                item.CreateResources(sender, args);
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
                return;

            if (disposing)
            {
                Loaded -= OnLoaded;
                Unloaded -= OnUnloaded;
                Renderers.CollectionChanged -= OnRenderersChanged;

                TearDownCanvas();

                _edgeFadeMaskRenderer.Dispose();

                foreach (var renderer in Renderers)
                {
                    renderer.Dispose();
                }
                Renderers.Clear();
            }

            _disposed = true;
        }
    }
}
