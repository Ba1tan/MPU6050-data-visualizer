using System;
using System.IO.Ports;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using System.Globalization;
using System.Linq;

namespace MPU6050Visualizer
{
    public partial class MainWindow : Window
    {
        private SerialPort serialPort;
        private DispatcherTimer updateTimer;
        private ModelVisual3D deviceModel;
        private RotateTransform3D rotateTransform;
        private AxisAngleRotation3D rotationX;
        private AxisAngleRotation3D rotationY;
        private AxisAngleRotation3D rotationZ;

        private double currentAngleX = 0;
        private double currentAngleY = 0;
        private double currentAngleZ = 0;

        private ComboBox portComboBox;
        private Button connectButton;
        private TextBlock statusText;
        private TextBlock angleDisplay;
        private Viewport3D viewport;

        public MainWindow()
        {
            InitializeComponent();
            InitializeSerialPort();
            InitializeTimer();
        }

        private void InitializeComponent()
        {
            Title = "MPU-6050 3D Visualizer";
            Width = 800;
            Height = 600;

            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel topPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(10),
                Background = Brushes.LightGray
            };

            topPanel.Children.Add(new Label { Content = "COM Port:" });

            portComboBox = new ComboBox
            {
                Width = 100,
                Margin = new Thickness(5)
            };
            portComboBox.ItemsSource = SerialPort.GetPortNames();
            if (portComboBox.Items.Count > 0)
                portComboBox.SelectedIndex = 0;
            topPanel.Children.Add(portComboBox);

            connectButton = new Button
            {
                Content = "Connect",
                Width = 100,
                Margin = new Thickness(5)
            };
            connectButton.Click += ConnectButton_Click;
            topPanel.Children.Add(connectButton);

            statusText = new TextBlock
            {
                Text = "Disconnected",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0),
                Foreground = Brushes.Red
            };
            topPanel.Children.Add(statusText);

            Grid.SetRow(topPanel, 0);
            mainGrid.Children.Add(topPanel);

            viewport = new Viewport3D();
            viewport.Camera = CreateCamera();

            ModelVisual3D lighting = new ModelVisual3D();
            lighting.Content = CreateLights();
            viewport.Children.Add(lighting);

            deviceModel = Create3DModel();
            viewport.Children.Add(deviceModel);

            Border viewportBorder = new Border
            {
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                Child = viewport
            };

            Grid.SetRow(viewportBorder, 1);
            mainGrid.Children.Add(viewportBorder);

            angleDisplay = new TextBlock
            {
                Text = "X: 0.0° | Y: 0.0° | Z: 0.0°",
                Margin = new Thickness(10),
                FontSize = 14,
                FontFamily = new FontFamily("Consolas")
            };

            Grid.SetRow(angleDisplay, 2);
            mainGrid.Children.Add(angleDisplay);

            Content = mainGrid;
        }

        private Camera CreateCamera()
        {
            PerspectiveCamera camera = new PerspectiveCamera();
            camera.Position = new Point3D(-5, 0, 0);
            camera.LookDirection = new Vector3D(1, 0, 0);
            camera.UpDirection = new Vector3D(0, 0, 1);
            camera.FieldOfView = 60;
            return camera;
        }

        private Model3DGroup CreateLights()
        {
            Model3DGroup lights = new Model3DGroup();

            lights.Children.Add(new AmbientLight(Colors.Black));

            lights.Children.Add(new DirectionalLight(Colors.White, new Vector3D(-1, -1, -1)));
            lights.Children.Add(new DirectionalLight(Colors.White, new Vector3D(1, 1, 1)));

            return lights;
        }

        private ModelVisual3D Create3DModel()
        {
            ModelVisual3D model = new ModelVisual3D();
            GeometryModel3D geometry = new GeometryModel3D();

            MeshGeometry3D mesh = CreateBoxMesh(1, 2, 0.2);
            geometry.Geometry = mesh;

            DiffuseMaterial material = new DiffuseMaterial(Brushes.Blue);
            DiffuseMaterial backMaterial = new DiffuseMaterial(Brushes.DarkBlue);
            geometry.Material = material;
            geometry.BackMaterial = backMaterial;

            Transform3DGroup transformGroup = new Transform3DGroup();

            rotationX = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
            rotationY = new AxisAngleRotation3D(new Vector3D(0, 1, 0), 0);
            rotationZ = new AxisAngleRotation3D(new Vector3D(0, 0, 1), 0);

            transformGroup.Children.Add(new RotateTransform3D(rotationX));
            transformGroup.Children.Add(new RotateTransform3D(rotationY));
            transformGroup.Children.Add(new RotateTransform3D(rotationZ));

            geometry.Transform = transformGroup;

            model.Content = geometry;
            return model;
        }

        private MeshGeometry3D CreateBoxMesh(double width, double height, double depth)
        {
            MeshGeometry3D mesh = new MeshGeometry3D();

            double w = width / 2;
            double h = height / 2;
            double d = depth / 2;

            mesh.Positions.Add(new Point3D(-w, -h, -d)); // 0
            mesh.Positions.Add(new Point3D(w, -h, -d));  // 1
            mesh.Positions.Add(new Point3D(w, h, -d));   // 2
            mesh.Positions.Add(new Point3D(-w, h, -d));  // 3
            mesh.Positions.Add(new Point3D(-w, -h, d));  // 4
            mesh.Positions.Add(new Point3D(w, -h, d));   // 5
            mesh.Positions.Add(new Point3D(w, h, d));    // 6
            mesh.Positions.Add(new Point3D(-w, h, d));   // 7

            // Front face
            mesh.TriangleIndices.Add(0); mesh.TriangleIndices.Add(1); mesh.TriangleIndices.Add(2);
            mesh.TriangleIndices.Add(0); mesh.TriangleIndices.Add(2); mesh.TriangleIndices.Add(3);

            // Back face
            mesh.TriangleIndices.Add(5); mesh.TriangleIndices.Add(4); mesh.TriangleIndices.Add(7);
            mesh.TriangleIndices.Add(5); mesh.TriangleIndices.Add(7); mesh.TriangleIndices.Add(6);

            // Left face
            mesh.TriangleIndices.Add(4); mesh.TriangleIndices.Add(0); mesh.TriangleIndices.Add(3);
            mesh.TriangleIndices.Add(4); mesh.TriangleIndices.Add(3); mesh.TriangleIndices.Add(7);

            // Right face
            mesh.TriangleIndices.Add(1); mesh.TriangleIndices.Add(5); mesh.TriangleIndices.Add(6);
            mesh.TriangleIndices.Add(1); mesh.TriangleIndices.Add(6); mesh.TriangleIndices.Add(2);

            // Top face
            mesh.TriangleIndices.Add(3); mesh.TriangleIndices.Add(2); mesh.TriangleIndices.Add(6);
            mesh.TriangleIndices.Add(3); mesh.TriangleIndices.Add(6); mesh.TriangleIndices.Add(7);

            // Bottom face
            mesh.TriangleIndices.Add(4); mesh.TriangleIndices.Add(5); mesh.TriangleIndices.Add(1);
            mesh.TriangleIndices.Add(4); mesh.TriangleIndices.Add(1); mesh.TriangleIndices.Add(0);

            return mesh;
        }

        private void InitializeSerialPort()
        {
            serialPort = new SerialPort();
            serialPort.BaudRate = 115200;
            serialPort.DataBits = 8;
            serialPort.Parity = Parity.None;
            serialPort.StopBits = StopBits.One;
            serialPort.DataReceived += SerialPort_DataReceived;
        }

        private void InitializeTimer()
        {
            updateTimer = new DispatcherTimer();
            updateTimer.Interval = TimeSpan.FromMilliseconds(16);
            updateTimer.Tick += UpdateTimer_Tick;
        }

        private void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            if (!serialPort.IsOpen)
            {
                try
                {
                    serialPort.PortName = portComboBox.SelectedItem?.ToString();
                    serialPort.Open();
                    connectButton.Content = "Disconnect";
                    statusText.Text = "Connected";
                    statusText.Foreground = Brushes.Green;
                    updateTimer.Start();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error connecting: {ex.Message}", "Connection Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                serialPort.Close();
                connectButton.Content = "Connect";
                statusText.Text = "Disconnected";
                statusText.Foreground = Brushes.Red;
                updateTimer.Stop();
            }
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                string data = serialPort.ReadLine().Trim();

                System.Diagnostics.Debug.WriteLine($"Received: {data}");

                if (data.StartsWith("ANGLE:"))
                {
                    data = data.Substring(6);
                    string[] values = data.Split(',');

                    if (values.Length >= 3)
                    {
                        bool xParsed = double.TryParse(values[0], NumberStyles.Float, CultureInfo.InvariantCulture, out currentAngleX);
                        bool yParsed = double.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out currentAngleY);
                        bool zParsed = double.TryParse(values[2], NumberStyles.Float, CultureInfo.InvariantCulture, out currentAngleZ);

                        // Debug output
                        System.Diagnostics.Debug.WriteLine($"Parsed - X: {currentAngleX} ({xParsed}), Y: {currentAngleY} ({yParsed}), Z: {currentAngleZ} ({zParsed})");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"Not enough values: {values.Length}");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"Data doesn't start with 'ANGLE:' - Raw: {data}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error: {ex.Message}");
            }
        }

        private void UpdateTimer_Tick(object sender, EventArgs e)
        {
            rotationX.Angle = currentAngleX;
            rotationY.Angle = currentAngleY;
            rotationZ.Angle = currentAngleZ;

            angleDisplay.Text = $"X: {currentAngleX:F1}° | Y: {currentAngleY:F1}° | Z: {currentAngleZ:F1}°";
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (serialPort?.IsOpen == true)
            {
                serialPort.Close();
            }
            updateTimer?.Stop();
        }
    }

    public class Program
    {
        [STAThread]
        public static void Main()
        {
            Application app = new Application();
            app.Run(new MainWindow());
        }

    }
}