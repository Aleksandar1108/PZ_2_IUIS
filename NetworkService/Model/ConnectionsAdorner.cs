using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace NetworkService
{
    internal class ConnectionsAdorner : Adorner
    {
        private readonly Func<IEnumerable<(Point A, Point B)>> _provider;

        public ConnectionsAdorner(UIElement adornedElement,
            Func<IEnumerable<(Point A, Point B)>> provider)
            : base(adornedElement)
        {
            _provider = provider;
            IsHitTestVisible = false;
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            var pen = new Pen(Brushes.Blue, 2);
            foreach (var (a, b) in _provider())
            {
                dc.DrawLine(pen, a, b);
            }
        }
    }
}
