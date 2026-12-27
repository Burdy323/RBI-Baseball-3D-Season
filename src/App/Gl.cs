using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace RbiSeason.App
{
    /// <summary>Minimal OpenGL 3.3 binding: only what the renderer calls.</summary>
    static unsafe class Gl
    {
        public const int COLOR = 0x4000, DEPTH = 0x100, TRIANGLES = 4, LINES = 1, BLEND = 0xBE2, DEPTH_TEST = 0xB71, CULL_FACE = 0xB44, SCISSOR_TEST = 0xC11, FLOAT = 0x1406, UBYTE = 0x1401, UINT = 0x1405,
            TEX2D = 0xDE1, RGBA = 0x1908, BGRA = 0x80E1, RGBA8 = 0x8058, SRGB8A8 = 0x8C43, NEAREST = 0x2600, LINEAR = 0x2601, LINEAR_MIP = 0x2703, MAG = 0x2800, MIN = 0x2801, WRAP_S = 0x2802, WRAP_T = 0x2803, CLAMP = 0x812F, REPEAT = 0x2901,
            ARRAY = 0x8892, ELEMENTS = 0x8893, STATIC = 0x88E4, STREAM = 0x88E0, FBO = 0x8D40, READ_FBO = 0x8CA8, DRAW_FBO = 0x8CA9, RBO = 0x8D41, COLOR0 = 0x8CE0, DEPTH_ATT = 0x8D00, DEPTH24 = 0x81A6, DEPTH_COMP = 0x1902, VERTEX = 0x8B31, FRAGMENT = 0x8B30,
            SRC_ALPHA = 0x302, ONE_MINUS_SRC_ALPHA = 0x303, ONE = 1, POLYGON_OFFSET = 0x8037, MULTISAMPLE = 0x809D, FRONT = 0x404, BACK = 0x405, LEQUAL = 0x203, LESS = 0x201;

        [DllImport("opengl32.dll")] public static extern void glEnable(int c);
        [DllImport("opengl32.dll")] public static extern void glDisable(int c);
        [DllImport("opengl32.dll")] public static extern void glClear(int m);
        [DllImport("opengl32.dll")] public static extern void glClearColor(float r, float g, float b, float a);
        [DllImport("opengl32.dll")] public static extern void glViewport(int x, int y, int w, int h);
        [DllImport("opengl32.dll")] public static extern void glScissor(int x, int y, int w, int h);
        [DllImport("opengl32.dll")] public static extern void glBlendFunc(int s, int d);
        [DllImport("opengl32.dll")] public static extern void glDepthFunc(int f);
        [DllImport("opengl32.dll")] public static extern void glDepthMask(byte on);
        [DllImport("opengl32.dll")] public static extern void glColorMask(byte r, byte g, byte b, byte a);
        [DllImport("opengl32.dll")] public static extern void glCullFace(int f);
        [DllImport("opengl32.dll")] public static extern void glPolygonOffset(float f, float u);
        [DllImport("opengl32.dll")] public static extern void glGenTextures(int n, out int t);
        [DllImport("opengl32.dll")] public static extern void glDeleteTextures(int n, ref int t);
        [DllImport("opengl32.dll")] public static extern void glBindTexture(int t, int i);
        [DllImport("opengl32.dll")] public static extern void glTexParameteri(int t, int p, int v);
        [DllImport("opengl32.dll")] public static extern void glTexParameterfv(int t, int p, float[] v);
        [DllImport("opengl32.dll")] public static extern void glTexImage2D(int t, int l, int f, int w, int h, int b, int fmt, int type, IntPtr d);
        [DllImport("opengl32.dll")] public static extern void glTexSubImage2D(int t, int l, int x, int y, int w, int h, int fmt, int type, IntPtr d);
        [DllImport("opengl32.dll")] public static extern void glDrawArrays(int m, int f, int n);
        [DllImport("opengl32.dll")] public static extern void glDrawElements(int m, int n, int type, IntPtr off);
        [DllImport("opengl32.dll")] public static extern void glReadPixels(int x, int y, int w, int h, int fmt, int type, IntPtr d);
        [DllImport("opengl32.dll")] public static extern int glGetError();
        [DllImport("opengl32.dll")] static extern IntPtr glGetString(int n);
        public static string Str(int n) { IntPtr p = glGetString(n); return p == IntPtr.Zero ? "" : Marshal.PtrToStringAnsi(p); }

        delegate void DGen(int n, out int id); delegate void DBind(int t, int id); delegate void DBufData(int t, IntPtr size, IntPtr d, int u); delegate void DBufSub(int t, IntPtr off, IntPtr size, IntPtr d); delegate int DCreate(int t); delegate int DCreate0();
        delegate void DSource(int s, int n, string[] src, int[] len); delegate void DI(int s); delegate void DII(int a, int b); delegate void DGetiv(int s, int p, out int v); delegate void DLog(int s, int max, out int len, StringBuilder sb);
        delegate int DLoc(int p, string n); delegate void DU1i(int l, int v); delegate void DU1f(int l, float v); delegate void DU2f(int l, float a, float b); delegate void DU3f(int l, float a, float b, float c); delegate void DU4f(int l, float a, float b, float c, float d);
        delegate void DUM(int l, int n, byte tr, float[] m); delegate void DUV(int l, int n, float[] v); delegate void DInst(int m, int f, int n, int k); delegate void DDiv(int i, int d); delegate void DAttr(int i, int n, int type, byte norm, int stride, IntPtr off); delegate void DFbTex(int t, int a, int tt, int tex, int l); delegate void DFbRb(int t, int a, int rt, int rb); delegate void DRbMs(int t, int s, int f, int w, int h);
        delegate void DBlit(int a, int b, int c, int d, int e, int f, int g, int h, int mask, int filter); delegate int DStatus(int t); delegate bool DSwap(int i); delegate void DDel(int n, ref int id); delegate void DBindAttr(int p, int i, string n);

        static DGen genBuffers, genVertexArrays, genFramebuffers, genRenderbuffers; static DBind bindBuffer, bindFramebuffer, bindRenderbuffer; static DI bindVertexArray, compileShader, linkProgram, useProgram, enableAttr, activeTexture, genMipmap; static DBufData bufferData; static DBufSub bufferSub;
        static DCreate createShader; static DCreate0 createProgram; static DSource shaderSource; static DII attachShader; static DGetiv getShaderiv, getProgramiv; static DLog shaderLog, programLog; static DLoc uniformLoc; static DU1i u1i; static DU1f u1f; static DU2f u2f; static DU3f u3f; static DU4f u4f; static DUM um4; static DUV u3fv;
        static DAttr attrPointer; static DFbTex fbTex; static DFbRb fbRb; static DRbMs rbMs; static DBlit blit; static DStatus fbStatus; static DSwap swapInterval; static DDel delBuffers, delFramebuffers, delRenderbuffers, delVertexArrays; static DBindAttr bindAttr;

        static DGetiv bufferParam; static DUV u4fv; static DInst drawInstanced; static DDiv attrDivisor;

        static T Get<T>(string n) where T : class
        {
            IntPtr p = Native.wglGetProcAddress(n); long v = p.ToInt64(); if (v >= -1 && v <= 3) throw new NotSupportedException("Your graphics driver does not offer " + n + " (OpenGL 3.3 is needed).");
            return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
        }
        public static void Load()
        {
            genBuffers = Get<DGen>("glGenBuffers"); genVertexArrays = Get<DGen>("glGenVertexArrays"); genFramebuffers = Get<DGen>("glGenFramebuffers"); genRenderbuffers = Get<DGen>("glGenRenderbuffers"); bindBuffer = Get<DBind>("glBindBuffer"); bindFramebuffer = Get<DBind>("glBindFramebuffer"); bindRenderbuffer = Get<DBind>("glBindRenderbuffer");
            bindVertexArray = Get<DI>("glBindVertexArray"); compileShader = Get<DI>("glCompileShader"); linkProgram = Get<DI>("glLinkProgram"); useProgram = Get<DI>("glUseProgram"); enableAttr = Get<DI>("glEnableVertexAttribArray"); activeTexture = Get<DI>("glActiveTexture"); genMipmap = Get<DI>("glGenerateMipmap");
            bufferData = Get<DBufData>("glBufferData"); bufferSub = Get<DBufSub>("glBufferSubData"); createShader = Get<DCreate>("glCreateShader"); createProgram = Get<DCreate0>("glCreateProgram"); shaderSource = Get<DSource>("glShaderSource"); attachShader = Get<DII>("glAttachShader"); getShaderiv = Get<DGetiv>("glGetShaderiv"); getProgramiv = Get<DGetiv>("glGetProgramiv"); shaderLog = Get<DLog>("glGetShaderInfoLog"); programLog = Get<DLog>("glGetProgramInfoLog");
            uniformLoc = Get<DLoc>("glGetUniformLocation"); u1i = Get<DU1i>("glUniform1i"); u1f = Get<DU1f>("glUniform1f"); u2f = Get<DU2f>("glUniform2f"); u3f = Get<DU3f>("glUniform3f"); u4f = Get<DU4f>("glUniform4f"); um4 = Get<DUM>("glUniformMatrix4fv"); u3fv = Get<DUV>("glUniform3fv"); attrPointer = Get<DAttr>("glVertexAttribPointer"); bindAttr = Get<DBindAttr>("glBindAttribLocation");
            bufferParam = Get<DGetiv>("glGetBufferParameteriv"); u4fv = Get<DUV>("glUniform4fv"); drawInstanced = Get<DInst>("glDrawArraysInstanced"); attrDivisor = Get<DDiv>("glVertexAttribDivisor");
            fbTex = Get<DFbTex>("glFramebufferTexture2D"); fbRb = Get<DFbRb>("glFramebufferRenderbuffer"); rbMs = Get<DRbMs>("glRenderbufferStorageMultisample"); blit = Get<DBlit>("glBlitFramebuffer"); fbStatus = Get<DStatus>("glCheckFramebufferStatus");
            delBuffers = Get<DDel>("glDeleteBuffers"); delFramebuffers = Get<DDel>("glDeleteFramebuffers"); delRenderbuffers = Get<DDel>("glDeleteRenderbuffers"); delVertexArrays = Get<DDel>("glDeleteVertexArrays");
            try { swapInterval = Get<DSwap>("wglSwapIntervalEXT"); } catch (NotSupportedException) { swapInterval = null; }
        }
        /// <summary>After the upload of a fixed mesh: is it really on the card? Drawing from a buffer the card had no room for would end the program inside the driver.</summary>
        static void Room(int bytes) { int n; bufferParam(ARRAY, 0x8764, out n); if (n != bytes) throw new NotSupportedException("The graphics card has not enough memory."); }
        public static void SwapInterval(int i) { if (swapInterval != null) swapInterval(i); }
        public static void UseTex(int unit, int tex) { activeTexture(0x84C0 + unit); glBindTexture(TEX2D, tex); if (unit != 0) activeTexture(0x84C0); }

        public static int Texture(int w, int h, int[] argb, bool smooth, bool repeat, bool mips)
        {
            int t; glGenTextures(1, out t); glBindTexture(TEX2D, t);
            fixed (int* p = argb) glTexImage2D(TEX2D, 0, RGBA8, w, h, 0, BGRA, UBYTE, (IntPtr)p);
            glTexParameteri(TEX2D, MIN, mips ? LINEAR_MIP : smooth ? LINEAR : NEAREST); glTexParameteri(TEX2D, MAG, smooth ? LINEAR : NEAREST); glTexParameteri(TEX2D, WRAP_S, repeat ? REPEAT : CLAMP); glTexParameteri(TEX2D, WRAP_T, repeat ? REPEAT : CLAMP);
            if (mips) { genMipmap(TEX2D); glTexParameteri(TEX2D, 0x84FE, 8); } return t;
        }
        public static void Update(int tex, int w, int h, int[] argb) { glBindTexture(TEX2D, tex); fixed (int* p = argb) glTexSubImage2D(TEX2D, 0, 0, 0, w, h, BGRA, UBYTE, (IntPtr)p); }
        /// <summary>New contents for a texture made with mips = true.</summary>
        public static void Refill(int tex, int w, int h, int[] argb) { Update(tex, w, h, argb); genMipmap(TEX2D); }

        /// <summary>Off-screen picture, optionally multisampled (resolved with Resolve).</summary>
        public sealed class Target
        {
            public int W, H, Tex, DepthTex, Samples; int fbo, ms, msc, msd, depth;
            public Target(int w, int h, int samples, bool withDepth, bool shadow)
            {
                W = w; H = h; Samples = samples; genFramebuffers(1, out fbo); bindFramebuffer(FBO, fbo);
                if (!shadow) { Tex = Texture(w, h, null, true, false, false); fbTex(FBO, COLOR0, TEX2D, Tex, 0); }
                else
                {
                    glGenTextures(1, out DepthTex); glBindTexture(TEX2D, DepthTex); glTexImage2D(TEX2D, 0, DEPTH24, w, h, 0, DEPTH_COMP, UINT, IntPtr.Zero);
                    glTexParameteri(TEX2D, MIN, LINEAR); glTexParameteri(TEX2D, MAG, LINEAR); glTexParameteri(TEX2D, WRAP_S, 0x812D); glTexParameteri(TEX2D, WRAP_T, 0x812D); glTexParameterfv(TEX2D, 0x1004, new float[] { 1, 1, 1, 1 }); glTexParameteri(TEX2D, 0x884C, 0x884E); glTexParameteri(TEX2D, 0x884D, LEQUAL);
                    fbTex(FBO, DEPTH_ATT, TEX2D, DepthTex, 0); glDrawBuffer(0); glReadBuffer(0);
                }
                if (withDepth && samples <= 1) { genRenderbuffers(1, out depth); bindRenderbuffer(RBO, depth); rbMs(RBO, 0, DEPTH24, w, h); fbRb(FBO, DEPTH_ATT, RBO, depth); }
                if (samples > 1)
                {
                    genFramebuffers(1, out ms); bindFramebuffer(FBO, ms); genRenderbuffers(1, out msc); bindRenderbuffer(RBO, msc); rbMs(RBO, samples, RGBA8, w, h); fbRb(FBO, COLOR0, RBO, msc);
                    genRenderbuffers(1, out msd); bindRenderbuffer(RBO, msd); rbMs(RBO, samples, DEPTH24, w, h); fbRb(FBO, DEPTH_ATT, RBO, msd);
                }
                int st = fbStatus(FBO); bindFramebuffer(FBO, 0); if (st != 0x8CD5) throw new NotSupportedException("The graphics driver refused an off-screen buffer (" + st.ToString("X") + ").");
            }
            public void Bind() { bindFramebuffer(FBO, Samples > 1 ? ms : fbo); glViewport(0, 0, W, H); }
            public void Resolve() { if (Samples > 1) { bindFramebuffer(READ_FBO, ms); bindFramebuffer(DRAW_FBO, fbo); blit(0, 0, W, H, 0, 0, W, H, COLOR, NEAREST); } bindFramebuffer(FBO, fbo); }
            public void Dispose()
            {
                if (Tex != 0) glDeleteTextures(1, ref Tex); if (DepthTex != 0) glDeleteTextures(1, ref DepthTex); delFramebuffers(1, ref fbo); if (depth != 0) delRenderbuffers(1, ref depth); if (ms != 0) { delFramebuffers(1, ref ms); delRenderbuffers(1, ref msc); delRenderbuffers(1, ref msd); }
            }
        }
        /// <summary>A picture whose depth can be read by shaders, with or without colour (floating point when hdr).</summary>
        public sealed class DepthTarget
        {
            public readonly int W, H; public int Tex, DepthTex; int fbo;
            public DepthTarget(int w, int h, bool colour)
            {
                W = w; H = h; genFramebuffers(1, out fbo); bindFramebuffer(FBO, fbo); glGenTextures(1, out DepthTex); glBindTexture(TEX2D, DepthTex); glTexImage2D(TEX2D, 0, 0x8CAC, w, h, 0, DEPTH_COMP, FLOAT, IntPtr.Zero);
                glTexParameteri(TEX2D, MIN, NEAREST); glTexParameteri(TEX2D, MAG, NEAREST); glTexParameteri(TEX2D, WRAP_S, CLAMP); glTexParameteri(TEX2D, WRAP_T, CLAMP); fbTex(FBO, DEPTH_ATT, TEX2D, DepthTex, 0);
                if (colour) { Tex = Texture(w, h, null, true, false, false); fbTex(FBO, COLOR0, TEX2D, Tex, 0); } else { glDrawBuffer(0); glReadBuffer(0); }
                int st = fbStatus(FBO); bindFramebuffer(FBO, 0); if (st != 0x8CD5) throw new NotSupportedException("The graphics driver refused a depth buffer (" + st.ToString("X") + ").");
            }
            public void Bind() { bindFramebuffer(FBO, fbo); glViewport(0, 0, W, H); }
            public void Dispose() { if (Tex != 0) glDeleteTextures(1, ref Tex); glDeleteTextures(1, ref DepthTex); delFramebuffers(1, ref fbo); }
        }
        [DllImport("opengl32.dll")] static extern void glDrawBuffer(int m);
        [DllImport("opengl32.dll")] static extern void glReadBuffer(int m);
        public static void BindScreen(int w, int h) { bindFramebuffer(FBO, 0); glViewport(0, 0, w, h); }

        public sealed class Shader
        {
            readonly int id; readonly Dictionary<string, int> loc = new Dictionary<string, int>();
            public Shader(string name, string vs, string fs, params string[] attribs)
            {
                id = createProgram(); foreach (int type in new int[] { VERTEX, FRAGMENT })
                {
                    int s = createShader(type), ok, n; string src = "#version 330\n" + (type == VERTEX ? vs : fs); shaderSource(s, 1, new string[] { src }, new int[] { src.Length }); compileShader(s); getShaderiv(s, 0x8B81, out ok);
                    if (ok == 0) { StringBuilder sb = new StringBuilder(4096); shaderLog(s, 4096, out n, sb); throw new NotSupportedException("Shader " + name + (type == VERTEX ? " (vertex): " : " (pixel): ") + sb); } attachShader(id, s);
                }
                for (int i = 0; i < attribs.Length; i++) bindAttr(id, i, attribs[i]);
                int ok2, n2; linkProgram(id); getProgramiv(id, 0x8B82, out ok2); if (ok2 == 0) { StringBuilder sb = new StringBuilder(4096); programLog(id, 4096, out n2, sb); throw new NotSupportedException("Shader " + name + " (link): " + sb); }
            }
            int L(string n) { int l; if (!loc.TryGetValue(n, out l)) loc[n] = l = uniformLoc(id, n); return l; }
            public Shader Use() { useProgram(id); return this; }
            public Shader Set(string n, int v) { u1i(L(n), v); return this; }
            public Shader Set(string n, float v) { u1f(L(n), v); return this; }
            public Shader Set(string n, float a, float b) { u2f(L(n), a, b); return this; }
            public Shader Set(string n, float a, float b, float c) { u3f(L(n), a, b, c); return this; }
            public Shader Set(string n, float a, float b, float c, float d) { u4f(L(n), a, b, c, d); return this; }
            public Shader Set3(string n, float[] v) { u3fv(L(n), v.Length / 3, v); return this; }
            public Shader Set4(string n, float[] v) { u4fv(L(n), v.Length / 4, v); return this; }
            public Shader Set(string n, float[] m) { um4(L(n), 1, 1, m); return this; }
        }

        /// <summary>Compact vertices of 12 bytes: three shorts of position and one of colour, then a normal and an occlusion value as signed bytes.</summary>
        public sealed class PackedMesh
        {
            int vao, vbo; public readonly int Count;
            public PackedMesh(byte[] v, int bytes)
            {
                genVertexArrays(1, out vao); genBuffers(1, out vbo); bindVertexArray(vao); bindBuffer(ARRAY, vbo); fixed (byte* p = v) bufferData(ARRAY, (IntPtr)bytes, (IntPtr)p, STATIC); Room(bytes); enableAttr(0); attrPointer(0, 4, 0x1402, 0, 12, IntPtr.Zero); enableAttr(1); attrPointer(1, 4, 0x1400, 1, 12, (IntPtr)8); bindVertexArray(0); Count = bytes / 12;
            }
            public void Draw() { bindVertexArray(vao); glDrawArrays(TRIANGLES, 0, Count); }
            public void Dispose() { delBuffers(1, ref vbo); delVertexArrays(1, ref vao); }
        }
        [DllImport("opengl32.dll")] static extern void glGetIntegerv(int n, out int v);
        static int most; public static int MaxSamples { get { if (most == 0) { int v; glGetIntegerv(0x8D57, out v); most = Math.Max(1, v); } return most; } }

        /// <summary>Vertex array of floats, uploaded once or every frame. Sizes: components per attribute.</summary>
        public sealed class Mesh
        {
            int vao, vbo, inst; readonly int stride; public int Count;
            public Mesh(params int[] sizes)
            {
                genVertexArrays(1, out vao); genBuffers(1, out vbo); bindVertexArray(vao); bindBuffer(ARRAY, vbo); foreach (int s in sizes) stride += s; int off = 0;
                for (int i = 0; i < sizes.Length; i++) { enableAttr(i); attrPointer(i, sizes[i], FLOAT, 0, stride * 4, (IntPtr)(off * 4)); off += sizes[i]; } bindVertexArray(0);
            }
            public void Upload(float[] v, int floats, bool stream) { bindBuffer(ARRAY, vbo); fixed (float* p = v) bufferData(ARRAY, (IntPtr)(floats * 4), (IntPtr)p, stream ? STREAM : STATIC); if (!stream) Room(floats * 4); Count = floats / stride; }
            public void Draw() { if (Count == 0) return; bindVertexArray(vao); glDrawArrays(TRIANGLES, 0, Count); }
            public void Draw(int first, int n) { bindVertexArray(vao); glDrawArrays(TRIANGLES, first, n); }
            /// <summary>A second buffer whose attributes advance once per instance; they follow this mesh's own attributes.</summary>
            public void Instances(int firstAttr, float[] v, params int[] sizes)
            {
                int st = 0, off = 0; foreach (int s in sizes) st += s; if (inst == 0) genBuffers(1, out inst); bindVertexArray(vao); bindBuffer(ARRAY, inst); fixed (float* p = v) bufferData(ARRAY, (IntPtr)(v.Length * 4), (IntPtr)p, STATIC); Room(v.Length * 4);
                for (int i = 0; i < sizes.Length; i++) { enableAttr(firstAttr + i); attrPointer(firstAttr + i, sizes[i], FLOAT, 0, st * 4, (IntPtr)(off * 4)); attrDivisor(firstAttr + i, 1); off += sizes[i]; } bindVertexArray(0);
            }
            public void DrawMany(int k) { if (Count == 0 || k == 0) return; bindVertexArray(vao); drawInstanced(TRIANGLES, 0, Count, k); }
            public void Dispose() { delBuffers(1, ref vbo); if (inst != 0) delBuffers(1, ref inst); delVertexArrays(1, ref vao); }
        }
    }
}
