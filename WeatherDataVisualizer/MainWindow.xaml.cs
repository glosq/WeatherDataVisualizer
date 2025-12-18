using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WeatherDataVisualizer
{
    // Абстрактный базовый класс для датчиков
    public abstract class Sensor
    {
        // Минимальное значение датчика
        public double MinValue { get; set; }
        // Максимальное значение датчика
        public double MaxValue { get; set; }
        // Текущее значение датчика
        public double CurrentValue { get; set; }
        // Имя датчика
        public string Name { get; set; }

        // Конструктор датчика
        protected Sensor(string name, double minValue, double maxValue)
        {
            Name = name;
            MinValue = minValue;
            MaxValue = maxValue;
            // Инициализируем текущее значение случайным значением в диапазоне
            CurrentValue = Random.Shared.NextDouble() * (MaxValue - MinValue) + MinValue;
        }

        // Абстрактный метод для генерации нового значения
        public abstract double GenerateNewValue();
    }

    // Класс барометра, наследуется от Sensor
    public class Barometer : Sensor
    {
        // Конструктор барометра
        public Barometer() : base("Barometer", 980.0, 1040.0) { }

        // Реализация генерации нового значения для барометра
        public override double GenerateNewValue()
        {
            // Генерируем новое значение с небольшим отклонением от текущего
            double change = (Random.Shared.NextDouble() - 0.5) * 3; // Изменение до ±1.5
            CurrentValue += change;

            // Ограничиваем значение в пределах диапазона
            if (CurrentValue < MinValue) CurrentValue = MinValue;
            if (CurrentValue > MaxValue) CurrentValue = MaxValue;

            return CurrentValue;
        }
    }

    // Класс анемометра, наследуется от Sensor
    public class Anemometer : Sensor
    {
        // Конструктор анемометра
        public Anemometer() : base("Anemometer", 0.0, 30.0) { }

        // Реализация генерации нового значения для анемометра
        public override double GenerateNewValue()
        {
            // Генерируем новое значение с небольшим отклонением от текущего
            double change = (Random.Shared.NextDouble() - 0.5) * 2; // Изменение до ±1.0
            CurrentValue += change;

            // Ограничиваем значение в пределах диапазона
            if (CurrentValue < MinValue) CurrentValue = MinValue;
            if (CurrentValue > MaxValue) CurrentValue = MaxValue;

            return CurrentValue;
        }
    }

    // Класс точки данных для хранения значений датчиков во времени
    public class DataPoint
    {
        // Временная метка точки
        public DateTime Timestamp { get; set; }
        // Значение барометра
        public double BarometerValue { get; set; }
        // Значение анемометра
        public double AnemometerValue { get; set; }

        // Конструктор точки данных
        public DataPoint(DateTime timestamp, double barometer, double anemometer)
        {
            Timestamp = timestamp;
            BarometerValue = barometer;
            AnemometerValue = anemometer;
        }
    }

    // Основное окно приложения
    public partial class MainWindow : Window
    {
        // Объект барометра
        private Barometer barometer;
        // Объект анемометра
        private Anemometer anemometer;
        // Коллекция точек данных для построения графика
        private List<DataPoint> dataPoints;
        // Таймер для обновления данных
        private System.Windows.Threading.DispatcherTimer dataTimer;
        // Флаг остановки таймера
        private bool isStopped = true;

        // Конструктор главного окна
        public MainWindow()
        {
            InitializeComponent();
            InitializeSensors();
            InitializeDataCollection();
            SetupTimer();
        }

        // Инициализация датчиков
        private void InitializeSensors()
        {
            barometer = new Barometer();
            anemometer = new Anemometer();
        }

        // Инициализация коллекции данных
        private void InitializeDataCollection()
        {
            dataPoints = new List<DataPoint>();
            // Инициализируем исторические данные за последние 30 минут
            var now = DateTime.Now;
            for (int i = 1800; i >= 0; i--) // 30 минут = 1800 секунд
            {
                var timestamp = now.AddSeconds(-i);
                var baroVal = barometer.GenerateNewValue();
                var anemoVal = anemometer.GenerateNewValue();
                dataPoints.Add(new DataPoint(timestamp, baroVal, anemoVal));
            }
        }

        // Настройка таймера для обновления данных
        private void SetupTimer()
        {
            dataTimer = new System.Windows.Threading.DispatcherTimer();
            dataTimer.Interval = TimeSpan.FromMilliseconds(500); // Обновление каждые 500мс для более быстрого графика
            dataTimer.Tick += DataTimer_Tick;
        }

        // Обработчик тика таймера
        private async void DataTimer_Tick(object sender, EventArgs e)
        {
            if (isStopped) return;

            // Генерируем новые значения датчиков
            double newBarometerValue = barometer.GenerateNewValue();
            double newAnemometerValue = anemometer.GenerateNewValue();

            // Добавляем новую точку данных
            dataPoints.Add(new DataPoint(DateTime.Now, newBarometerValue, newAnemometerValue));

            // Удаляем старые точки данных старше 30 минут
            var cutoffTime = DateTime.Now.AddMinutes(-30);
            dataPoints = dataPoints.Where(dp => dp.Timestamp >= cutoffTime).ToList();

            // Обновляем отображение текущих значений
            UpdateCurrentValuesDisplay();

            // Перерисовываем график асинхронно
            await RedrawChartAsync();
        }

        // Обновление отображения текущих значений
        private void UpdateCurrentValuesDisplay()
        {
            CurrentBarometerValue.Text = $"{barometer.CurrentValue:F1} гПа";
            CurrentAnemometerValue.Text = $"{anemometer.CurrentValue:F1} м/с";

            // Вычисляем средние значения за последние 30 минут
            var avgValues = CalculateAverageValues();
            AvgBarometerValue.Text = $"{avgValues.barometerAvg:F1} гПа";
            AvgAnemometerValue.Text = $"{avgValues.anemometerAvg:F1} м/с";
        }

        // Вычисление средних значений за последние 30 минут
        private (double barometerAvg, double anemometerAvg) CalculateAverageValues()
        {
            if (dataPoints.Count == 0)
                return (0.0, 0.0);

            double totalBarometer = 0;
            double totalAnemometer = 0;

            foreach (var point in dataPoints)
            {
                totalBarometer += point.BarometerValue;
                totalAnemometer += point.AnemometerValue;
            }

            double avgBarometer = totalBarometer / dataPoints.Count;
            double avgAnemometer = totalAnemometer / dataPoints.Count;

            return (avgBarometer, avgAnemometer);
        }

        // Асинхронная перерисовка графика
        private async Task RedrawChartAsync()
        {
            await Task.Run(() =>
            {
                Dispatcher.Invoke(() =>
                {
                    // Очищаем холст перед рисованием
                    ChartCanvas.Children.Clear();

                    // Если нет данных, выходим
                    if (dataPoints.Count < 2) return;

                    // Получаем размеры холста
                    double canvasWidth = ChartCanvas.ActualWidth;
                    double canvasHeight = ChartCanvas.ActualHeight;

                    // Резервируем место для отступов
                    double margin = 60;
                    double chartWidth = canvasWidth - 2 * margin;
                    double chartHeight = canvasHeight - 2 * margin;

                    // Определяем диапазоны значений
                    var minBarometer = dataPoints.Min(p => p.BarometerValue);
                    var maxBarometer = dataPoints.Max(p => p.BarometerValue);
                    var minAnemometer = dataPoints.Min(p => p.AnemometerValue);
                    var maxAnemometer = dataPoints.Max(p => p.AnemometerValue);

                    // Вычисляем масштаб для нормализации значений
                    double barometerRange = maxBarometer - minBarometer;
                    if (barometerRange == 0) barometerRange = 1; // Избегаем деления на ноль
                    double anemometerRange = maxAnemometer - minAnemometer;
                    if (anemometerRange == 0) anemometerRange = 1;

                    // Рисуем сетку
                    DrawGridLines(chartWidth, chartHeight, margin);

                    // Рисуем график барометра
                    DrawSensorLine(dataPoints, dp => dp.BarometerValue, minBarometer, barometerRange,
                        Colors.LimeGreen, 2, margin, chartWidth, chartHeight);

                    // Рисуем график анемометра
                    DrawSensorLine(dataPoints, dp => dp.AnemometerValue, minAnemometer, anemometerRange,
                        Colors.DeepSkyBlue, 2, margin, chartWidth, chartHeight);

                    // Рисуем оси
                    DrawAxes(margin, chartWidth, chartHeight);

                    // Добавляем подписи к осям
                    DrawAxisLabels(margin, chartWidth, chartHeight, minBarometer, maxBarometer, minAnemometer, maxAnemometer);

                    // Рисуем легенду
                    DrawLegend(margin, canvasWidth, canvasHeight);
                });
            });
        }

        // Рисование линии графика для датчика
        private void DrawSensorLine(List<DataPoint> points, Func<DataPoint, double> valueSelector,
            double minValue, double valueRange, Color color, int thickness,
            double margin, double chartWidth, double chartHeight)
        {
            // Создаем кисть для линии
            var pen = new Pen(new SolidColorBrush(color), thickness);

            // Создаем путь для линии графика
            var pathGeometry = new PathGeometry();
            var pathFigure = new PathFigure();

            // Находим самую раннюю и самую позднюю метки времени
            var minTime = points.Min(p => p.Timestamp);
            var maxTime = points.Max(p => p.Timestamp);
            var timeSpan = maxTime.Subtract(minTime).TotalSeconds;

            // Если временной промежуток равен нулю, выходим
            if (timeSpan == 0) return;

            // Рассчитываем координаты первой точки
            var firstPoint = points[0];
            double x0 = margin + (firstPoint.Timestamp.Subtract(minTime).TotalSeconds / timeSpan) * chartWidth;
            double y0 = margin + chartHeight - ((valueSelector(firstPoint) - minValue) / valueRange) * chartHeight;
            pathFigure.StartPoint = new Point(x0, y0);

            // Добавляем остальные точки к пути
            for (int i = 1; i < points.Count; i++)
            {
                var point = points[i];
                double x = margin + (point.Timestamp.Subtract(minTime).TotalSeconds / timeSpan) * chartWidth;
                double y = margin + chartHeight - ((valueSelector(point) - minValue) / valueRange) * chartHeight;

                // Добавляем линию к следующей точке
                pathFigure.Segments.Add(new LineSegment(new Point(x, y), true));
            }

            pathGeometry.Figures.Add(pathFigure);

            // Создаем и добавляем фигуру пути на холст
            var path = new Path
            {
                Stroke = pen.Brush,
                StrokeThickness = pen.Thickness,
                Data = pathGeometry
            };

            ChartCanvas.Children.Add(path);
        }

        // Рисование сетки
        private void DrawGridLines(double chartWidth, double chartHeight, double margin)
        {
            var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)), 1);

            // Вертикальные линии сетки (по времени)
            int verticalLines = 10;
            for (int i = 0; i <= verticalLines; i++)
            {
                double x = margin + (i * 1.0 / verticalLines) * chartWidth;
                var line = new Line
                {
                    X1 = x,
                    Y1 = margin,
                    X2 = x,
                    Y2 = margin + chartHeight,
                    Stroke = gridPen.Brush,
                    StrokeThickness = gridPen.Thickness
                };
                ChartCanvas.Children.Add(line);
            }

            // Горизонтальные линии сетки (по значениям)
            int horizontalLines = 8;
            for (int i = 0; i <= horizontalLines; i++)
            {
                double y = margin + (i * 1.0 / horizontalLines) * chartHeight;
                var line = new Line
                {
                    X1 = margin,
                    Y1 = y,
                    X2 = margin + chartWidth,
                    Y2 = y,
                    Stroke = gridPen.Brush,
                    StrokeThickness = gridPen.Thickness
                };
                ChartCanvas.Children.Add(line);
            }
        }

        // Рисование осей
        private void DrawAxes(double margin, double chartWidth, double chartHeight)
        {
            var axisPen = new Pen(new SolidColorBrush(Colors.White), 2);

            // Ось X (время)
            var xAxis = new Line
            {
                X1 = margin,
                Y1 = margin + chartHeight,
                X2 = margin + chartWidth,
                Y2 = margin + chartHeight,
                Stroke = axisPen.Brush,
                StrokeThickness = axisPen.Thickness
            };
            ChartCanvas.Children.Add(xAxis);

            // Ось Y (значения)
            var yAxis = new Line
            {
                X1 = margin,
                Y1 = margin,
                X2 = margin,
                Y2 = margin + chartHeight,
                Stroke = axisPen.Brush,
                StrokeThickness = axisPen.Thickness
            };
            ChartCanvas.Children.Add(yAxis);
        }

        // Рисование подписей к осям
        private void DrawAxisLabels(double margin, double chartWidth, double chartHeight,
            double minBarometer, double maxBarometer, double minAnemometer, double maxAnemometer)
        {
            var labelBrush = new SolidColorBrush(Colors.LightGray);
            var fontSize = 10.0;

            // Подпись оси X (время)
            var timeLabel = new TextBlock
            {
                Text = "Время",
                Foreground = labelBrush,
                FontSize = fontSize
            };
            Canvas.SetTop(timeLabel, margin + chartHeight + 10);
            Canvas.SetLeft(timeLabel, margin + chartWidth / 2 - 20);
            ChartCanvas.Children.Add(timeLabel);

            // Подпись оси Y (значения датчиков)
            var valueLabel = new TextBlock
            {
                Text = "Значения",
                Foreground = labelBrush,
                FontSize = fontSize
            };
            Canvas.SetTop(valueLabel, margin - 25);
            Canvas.SetLeft(valueLabel, margin - 30);
            ChartCanvas.Children.Add(valueLabel);

            // Надписи значений на оси Y для барометра
            for (int i = 0; i <= 5; i++)
            {
                double value = minBarometer + (maxBarometer - minBarometer) * i / 5.0;
                double yPos = margin + chartHeight - (value - minBarometer) / (maxBarometer - minBarometer) * chartHeight;

                var textBlock = new TextBlock
                {
                    Text = $"{value:F0}",
                    Foreground = new SolidColorBrush(Colors.GreenYellow),
                    FontSize = 9
                };
                Canvas.SetTop(textBlock, yPos - 6);
                Canvas.SetLeft(textBlock, margin - 50);
                ChartCanvas.Children.Add(textBlock);
            }

            // Надписи значений на оси Y для анемометра
            for (int i = 0; i <= 5; i++)
            {
                double value = minAnemometer + (maxAnemometer - minAnemometer) * i / 5.0;
                double yPos = margin + chartHeight - (value - minAnemometer) / (maxAnemometer - minAnemometer) * chartHeight;

                var textBlock = new TextBlock
                {
                    Text = $"{value:F0}",
                    Foreground = new SolidColorBrush(Colors.LightBlue),
                    FontSize = 9
                };
                Canvas.SetTop(textBlock, yPos - 6);
                Canvas.SetLeft(textBlock, margin + chartWidth + 5);
                ChartCanvas.Children.Add(textBlock);
            }

            // Подписи временных меток на оси X
            var minTime = dataPoints.Min(p => p.Timestamp);
            var maxTime = dataPoints.Max(p => p.Timestamp);
            var timeSpan = maxTime.Subtract(minTime);

            for (int i = 0; i <= 10; i++)
            {
                var timePoint = minTime.AddSeconds(timeSpan.TotalSeconds * i / 10.0);
                double xPos = margin + (i * 1.0 / 10) * chartWidth;

                var timeText = new TextBlock
                {
                    Text = timePoint.ToString("HH:mm"),
                    Foreground = labelBrush,
                    FontSize = 9
                };
                Canvas.SetTop(timeText, margin + chartHeight + 25);
                Canvas.SetLeft(timeText, xPos - 20);
                ChartCanvas.Children.Add(timeText);
            }
        }

        // Рисование легенды
        private void DrawLegend(double margin, double canvasWidth, double canvasHeight)
        {
            // Легенда для барометра
            var barometerLegend = new Rectangle
            {
                Width = 15,
                Height = 3,
                Fill = new SolidColorBrush(Colors.LimeGreen),
                Margin = new Thickness(canvasWidth - 200, margin + 10, 0, 0)
            };
            Canvas.SetTop(barometerLegend, margin + 10);
            Canvas.SetLeft(barometerLegend, canvasWidth - 200);
            ChartCanvas.Children.Add(barometerLegend);

            var barometerText = new TextBlock
            {
                Text = "Барометр",
                Foreground = new SolidColorBrush(Colors.White),
                FontSize = 12
            };
            Canvas.SetTop(barometerText, margin + 5);
            Canvas.SetLeft(barometerText, canvasWidth - 180);
            ChartCanvas.Children.Add(barometerText);

            // Легенда для анемометра
            var anemometerLegend = new Rectangle
            {
                Width = 15,
                Height = 3,
                Fill = new SolidColorBrush(Colors.DeepSkyBlue),
                Margin = new Thickness(canvasWidth - 200, margin + 30, 0, 0)
            };
            Canvas.SetTop(anemometerLegend, margin + 30);
            Canvas.SetLeft(anemometerLegend, canvasWidth - 200);
            ChartCanvas.Children.Add(anemometerLegend);

            var anemometerText = new TextBlock
            {
                Text = "Анемометр",
                Foreground = new SolidColorBrush(Colors.White),
                FontSize = 12
            };
            Canvas.SetTop(anemometerText, margin + 25);
            Canvas.SetLeft(anemometerText, canvasWidth - 180);
            ChartCanvas.Children.Add(anemometerText);
        }

        // Обработчик кнопки Запустить
        private void StartBtn_Click(object sender, RoutedEventArgs e)
        {
            isStopped = false;
            dataTimer.Start();
        }

        // Обработчик кнопки Пауза
        private void PauseBtn_Click(object sender, RoutedEventArgs e)
        {
            isStopped = true;
            dataTimer.Stop();
        }

        // Обработчик кнопки Стоп
        private void StopBtn_Click(object sender, RoutedEventArgs e)
        {
            isStopped = true;
            dataTimer.Stop();
            // Очищаем все данные
            dataPoints.Clear();
            // Обновляем отображение
            ChartCanvas.Children.Clear();
            CurrentBarometerValue.Text = "0.0 гПа";
            CurrentAnemometerValue.Text = "0.0 м/с";
            AvgBarometerValue.Text = "0.0 гПа";
            AvgAnemometerValue.Text = "0.0 м/с";
        }
    }
}