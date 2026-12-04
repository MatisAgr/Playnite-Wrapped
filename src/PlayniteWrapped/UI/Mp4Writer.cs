using System;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// MP4 (H.264) through Media Foundation's sink writer: the encoder built into Windows, nothing downloaded.
    /// Windows "N" editions lack it until the Media Feature Pack is installed: check Available first.
    /// </summary>
    public sealed class Mp4Writer : IFrameWriter
    {
        private const int Version = 0x00020070, NoSockets = 1;
        private readonly IMFSinkWriter writer;
        private readonly int width, height, stream;
        private readonly long frameTicks;
        private readonly byte[] pixels;
        private long time;

        public static bool Available
        {
            get
            {
                try { MFStartup(Version, NoSockets); MFShutdown(); return true; }
                catch (Exception) { return false; } // DllNotFoundException on Windows N
            }
        }

        public Mp4Writer(string path, int width, int height, int fps)
        {
            this.width = width;
            this.height = height;
            frameTicks = 10000000L / fps;
            pixels = new byte[width * height * 4];
            MFStartup(Version, NoSockets);
            try
            {
                MFCreateSinkWriterFromURL(path, IntPtr.Zero, IntPtr.Zero, out writer);
                var output = Type(H264, width, height, fps);
                output.SetUINT32(AvgBitrate, Math.Max(500000, (int)(width * height * fps * 0.13)));
                writer.AddStream(output, out stream);
                var input = Type(Rgb32, width, height, fps);
                writer.SetInputMediaType(stream, input, IntPtr.Zero);
                writer.BeginWriting();
                Marshal.ReleaseComObject(output);
                Marshal.ReleaseComObject(input);
            }
            catch
            {
                if (writer != null) Marshal.ReleaseComObject(writer);
                MFShutdown();
                throw;
            }
        }

        private static IMFMediaType Type(Guid subtype, int width, int height, int fps)
        {
            MFCreateMediaType(out var t);
            var video = VideoMajor;
            t.SetGUID(MajorType, ref video);
            t.SetGUID(Subtype, ref subtype);
            t.SetUINT32(InterlaceMode, 2); // progressive
            t.SetUINT64(FrameSize, ((long)width << 32) | (uint)height);
            t.SetUINT64(FrameRate, ((long)fps << 32) | 1);
            t.SetUINT64(PixelAspect, (1L << 32) | 1);
            return t;
        }

        public void Write(BitmapSource frame)
        {
            if (frame.PixelWidth != width || frame.PixelHeight != height) throw new ArgumentException("Frame size changed");
            var stride = width * 4;
            frame.CopyPixels(pixels, stride, 0); // BGRA, the byte order of RGB32
            MFCreateMemoryBuffer(pixels.Length, out var buffer);
            MFCreateSample(out var sample);
            try
            {
                buffer.Lock(out var ptr, out _, out _);
                // Media Foundation reads RGB images bottom-up.
                for (var y = 0; y < height; y++) Marshal.Copy(pixels, y * stride, IntPtr.Add(ptr, (height - 1 - y) * stride), stride);
                buffer.Unlock();
                buffer.SetCurrentLength(pixels.Length);
                sample.AddBuffer(buffer);
                sample.SetSampleTime(time);
                sample.SetSampleDuration(frameTicks);
                writer.WriteSample(stream, sample);
                time += frameTicks;
            }
            finally
            {
                // A 1080p frame is 8 MB of native memory: release it now, not when the GC gets round to it.
                Marshal.ReleaseComObject(sample);
                Marshal.ReleaseComObject(buffer);
            }
        }

        public void Dispose()
        {
            try { writer.FinalizeFile(); }
            finally
            {
                Marshal.ReleaseComObject(writer);
                MFShutdown();
            }
        }

        private static readonly Guid MajorType = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static readonly Guid Subtype = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid AvgBitrate = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
        private static readonly Guid InterlaceMode = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
        private static readonly Guid FrameSize = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
        private static readonly Guid FrameRate = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
        private static readonly Guid PixelAspect = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
        private static readonly Guid VideoMajor = new Guid("73646976-0000-0010-8000-00aa00389b71");
        private static readonly Guid H264 = new Guid("34363248-0000-0010-8000-00aa00389b71");
        private static readonly Guid Rgb32 = new Guid("00000016-0000-0010-8000-00aa00389b71");

        [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)] private static extern void MFStartup(int version, int flags);
        [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)] private static extern void MFShutdown();
        [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)] private static extern void MFCreateMediaType(out IMFMediaType type);
        [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)] private static extern void MFCreateSample(out IMFSample sample);
        [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)] private static extern void MFCreateMemoryBuffer(int maxLength, out IMFMediaBuffer buffer);
        [DllImport("mfreadwrite.dll", ExactSpelling = true, PreserveSig = false)]
        private static extern void MFCreateSinkWriterFromURL([MarshalAs(UnmanagedType.LPWStr)] string url, IntPtr byteStream, IntPtr attributes, out IMFSinkWriter writer);

        // COM interfaces: only the vtable slots up to the last method used are declared. The aNN placeholders stand
        // for IMFAttributes methods that are never called but keep the slots in order.
        [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFMediaType
        {
            void a00(); void a01(); void a02(); void a03(); void a04(); void a05(); void a06(); void a07(); void a08();
            void a09(); void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17();
            void SetUINT32([In] ref Guid key, int value);
            void SetUINT64([In] ref Guid key, long value);
            void a20();
            void SetGUID([In] ref Guid key, [In] ref Guid value);
        }

        [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFSample
        {
            void a00(); void a01(); void a02(); void a03(); void a04(); void a05(); void a06(); void a07(); void a08(); void a09();
            void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17(); void a18(); void a19();
            void a20(); void a21(); void a22(); void a23(); void a24(); void a25(); void a26(); void a27(); void a28(); void a29();
            void GetSampleFlags(out int flags);
            void SetSampleFlags(int flags);
            void GetSampleTime(out long time);
            void SetSampleTime(long time);
            void GetSampleDuration(out long duration);
            void SetSampleDuration(long duration);
            void GetBufferCount(out int count);
            void GetBufferByIndex(int index, out IMFMediaBuffer buffer);
            void ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
            void AddBuffer(IMFMediaBuffer buffer);
        }

        [ComImport, Guid("045fa593-8799-42b8-bc8d-8968c6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFMediaBuffer
        {
            void Lock(out IntPtr buffer, out int maxLength, out int currentLength);
            void Unlock();
            void GetCurrentLength(out int length);
            void SetCurrentLength(int length);
        }

        [ComImport, Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFSinkWriter
        {
            void AddStream(IMFMediaType type, out int streamIndex);
            void SetInputMediaType(int streamIndex, IMFMediaType type, IntPtr encodingParameters);
            void BeginWriting();
            void WriteSample(int streamIndex, IMFSample sample);
            void SendStreamTick(int streamIndex, long timestamp);
            void PlaceMarker(int streamIndex, IntPtr context);
            void NotifyEndOfSegment(int streamIndex);
            void Flush(int streamIndex);
            void FinalizeFile();
        }
    }
}
