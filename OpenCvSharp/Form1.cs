using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using OpenCvSharp;
using OpenCvSharp.Extensions;

namespace OpenCvSharp
{
    public partial class Form1 : Form
    {
        VideoCapture _capture;
        Thread _thread;
        volatile bool _running;
        volatile int _mode = 0;
        ComboBox _combo;
        Button _btnSnap;

        public Form1()
        {
            InitializeComponent();
            this.Text = "Webcam Image Processing";
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.Height = 380;

            _combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Left = 12,
                Top = 400,
                Width = 220
            };
            _combo.Items.AddRange(new object[] { "Original", "Gray", "Edges (Canny)", "Blur", "Invert" });
            _combo.SelectedIndex = 0;
            _combo.SelectedIndexChanged += (s, e) => _mode = _combo.SelectedIndex;

            _btnSnap = new Button { Text = "Save Snapshot", Left = 250, Top = 399, Width = 130 };
            _btnSnap.Click += BtnSnap_Click;

            this.Controls.Add(_combo);
            this.Controls.Add(_btnSnap);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            _capture = new VideoCapture(0);
            if (!_capture.IsOpened())
            {
                MessageBox.Show("No camera available");
                return;
            }
            _running = true;
            _thread = new Thread(CaptureVideo) { IsBackground = true };
            _thread.Start();
        }

        void CaptureVideo()
        {
            using (var frame = new Mat())
            using (var gray = new Mat())
            using (var tmp = new Mat())
            using (var result = new Mat())
            {
                while (_running)
                {
                    if (!_capture.Read(frame) || frame.Empty())
                    {
                        Thread.Sleep(10);
                        continue;
                    }

                    switch (_mode)
                    {
                        case 1: // Gray
                            Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
                            Cv2.CvtColor(gray, result, ColorConversionCodes.GRAY2BGR);
                            break;
                        case 2: // Canny edges
                            Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
                            Cv2.GaussianBlur(gray, tmp, new OpenCvSharp.Size(5, 5), 0);
                            Cv2.Canny(tmp, gray, 80, 160);
                            Cv2.CvtColor(gray, result, ColorConversionCodes.GRAY2BGR);
                            break;
                        case 3: // Blur
                            Cv2.GaussianBlur(frame, result, new OpenCvSharp.Size(21, 21), 0);
                            break;
                        case 4: // Invert
                            Cv2.BitwiseNot(frame, result);
                            break;
                        default:
                            frame.CopyTo(result);
                            break;
                    }

                    var bmp = BitmapConverter.ToBitmap(result);
                    try
                    {
                        BeginInvoke(new Action(() =>
                        {
                            var old = pictureBox1.Image;
                            pictureBox1.Image = bmp;
                            if (old != null) old.Dispose();
                        }));
                    }
                    catch (InvalidOperationException)
                    {
                        bmp.Dispose();
                        break;
                    }
                }
            }
        }

        private void BtnSnap_Click(object sender, EventArgs e)
        {
            if (pictureBox1.Image == null) return;
            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                "snapshot_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            pictureBox1.Image.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            MessageBox.Show("Saved: " + path);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            _running = false;
            if (_thread != null) _thread.Join(500);
            if (_capture != null) { _capture.Release(); _capture.Dispose(); }
        }
    }
}