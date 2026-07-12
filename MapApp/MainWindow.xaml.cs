using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace MapApp
{
    public partial class MainWindow : Window
    {
        // 렌더링할 위경도 경계 (한반도 범위)
        private readonly double MinLon = 125.0; 
        private readonly double MaxLon = 130.0; 
        private readonly double MinLat = 33.0;  
        private readonly double MaxLat = 39.0;  

        // 한반도 해안선 간소화 좌표 (위도, 경도)
        private readonly double[,] KoreaOutline = new double[,]
        {
            { 38.5, 128.3 }, { 37.8, 128.9 }, { 36.0, 129.5 }, { 35.5, 129.3 },
            { 35.1, 129.1 }, { 34.7, 128.6 }, { 34.3, 126.5 }, { 34.8, 126.3 },
            { 35.8, 126.5 }, { 36.7, 126.1 }, { 37.4, 126.6 }, { 37.8, 126.4 },
            { 38.0, 125.0 }, { 38.5, 128.3 }
        };

        private Path? targetPath;
        private RotateTransform? targetHeading;

        public MainWindow()
        {
            InitializeComponent();
            InitializeTargetIcon();
        }

        private void InitializeTargetIcon()
        {
            targetHeading = new RotateTransform(0, 10, 10); // 중심점(10,10) 기준 회전
            targetPath = new Path
            {
                Fill = Brushes.Red,
                Width = 20,
                Height = 20,
                Stretch = Stretch.Fill,
                Data = Geometry.Parse("M 0,20 L 10,0 L 20,20 Z"),
                RenderTransform = targetHeading,
                Visibility = Visibility.Collapsed // 캔버스가 그려지기 전까지 숨김
            };
        }

        private void MapCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (MapCanvas.ActualWidth == 0 || MapCanvas.ActualHeight == 0) return;
            
            DrawVectorMap();
            
            // 테스트용 데이터: 대전 부근, 45도 침로
            UpdateTargetPosition(36.35, 127.38, 45); 
        }

        /// <summary>
        /// 위도를 메르카토르 Y값으로 변환
        /// </summary>
        private double LatToMercatorY(double lat)
        {
            double latRadians = lat * Math.PI / 180.0;
            return Math.Log(Math.Tan(Math.PI / 4.0 + latRadians / 2.0));
        }

        /// <summary>
        /// 위경도를 캔버스 내 픽셀(X, Y)로 변환
        /// </summary>
        private Point ConvertToPixel(double lat, double lon)
        {
            double canvasWidth = MapCanvas.ActualWidth;
            double canvasHeight = MapCanvas.ActualHeight;

            // X 좌표 (경도 선형 보간)
            double x = ((lon - MinLon) / (MaxLon - MinLon)) * canvasWidth;

            // Y 좌표 (위도 메르카토르 보간)
            double minMercY = LatToMercatorY(MinLat);
            double maxMercY = LatToMercatorY(MaxLat);
            double currentMercY = LatToMercatorY(lat);

            double latRatio = (currentMercY - minMercY) / (maxMercY - minMercY);
            double y = canvasHeight - (latRatio * canvasHeight); // WPF는 위가 0이므로 반전

            return new Point(x, y);
        }

        private void DrawVectorMap()
        {
            MapCanvas.Children.Clear();

            Polygon land = new Polygon
            {
                Fill = new SolidColorBrush(Color.FromRgb(100, 150, 100)),
                Stroke = Brushes.LightGreen,
                StrokeThickness = 1
            };

            for (int i = 0; i < KoreaOutline.GetLength(0); i++)
            {
                Point p = ConvertToPixel(KoreaOutline[i, 0], KoreaOutline[i, 1]);
                land.Points.Add(p);
            }

            MapCanvas.Children.Add(land);
            
            // 타겟 아이콘을 캔버스에 추가
            if (targetPath != null)
            {
                MapCanvas.Children.Add(targetPath);
            }
        }

        public void UpdateTargetPosition(double lat, double lon, double heading)
        {
            if (targetPath == null || targetHeading == null) return;

            Point p = ConvertToPixel(lat, lon);

            Canvas.SetLeft(targetPath, p.X - (targetPath.Width / 2));
            Canvas.SetTop(targetPath, p.Y - (targetPath.Height / 2));

            targetHeading.Angle = heading;
            targetPath.Visibility = Visibility.Visible;
        }
    }
}