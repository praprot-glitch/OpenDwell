using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
class CreateOpenDwellIcon {
 static GraphicsPath Rounded(RectangleF r,float radius){var p=new GraphicsPath();float d=radius*2;p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 static Bitmap Draw(int size){int factor=4;var large=new Bitmap(size*factor,size*factor,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(large)){
 g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.ScaleTransform(large.Width/256f,large.Height/256f);
 using(var bg=Rounded(new RectangleF(4,4,248,248),44))using(var fill=new SolidBrush(Color.FromArgb(25,27,29)))g.FillPath(fill,bg);
 using(var border=Rounded(new RectangleF(6,6,244,244),42))using(var pen=new Pen(Color.FromArgb(61,65,68),3))g.DrawPath(pen,border);
 var bounds=new RectangleF(40,38,176,176);
 using(var track=new Pen(Color.FromArgb(197,202,204),13)){track.StartCap=LineCap.Round;track.EndCap=LineCap.Round;g.DrawEllipse(track,bounds);}
 using(var arc=new Pen(Color.FromArgb(74,232,125),14)){arc.StartCap=LineCap.Round;arc.EndCap=LineCap.Round;g.DrawArc(arc,bounds,-112,222);}
 PointF[] points={new PointF(89,64),new PointF(89,183),new PointF(119,153),new PointF(141,198),new PointF(165,186),new PointF(143,142),new PointF(186,142)};
 using(var p=new GraphicsPath()){p.AddPolygon(points);using(var outline=new Pen(Color.FromArgb(25,27,29),12)){outline.LineJoin=LineJoin.Round;g.DrawPath(outline,p);}using(var white=new SolidBrush(Color.FromArgb(250,252,252)))g.FillPath(white,p);}
 }
 var output=new Bitmap(size,size,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(output)){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.DrawImage(large,new Rectangle(0,0,size,size),0,0,large.Width,large.Height,GraphicsUnit.Pixel);}large.Dispose();return output;}
 static byte[] DIB(Bitmap image){using(var data=new MemoryStream())using(var w=new BinaryWriter(data)){int size=image.Width,maskStride=((size+31)/32)*4;w.Write(40);w.Write(size);w.Write(size*2);w.Write((ushort)1);w.Write((ushort)32);w.Write(0);w.Write(size*size*4);w.Write(0);w.Write(0);w.Write(0);w.Write(0);for(int y=size-1;y>=0;y--)for(int x=0;x<size;x++){Color c=image.GetPixel(x,y);w.Write(c.B);w.Write(c.G);w.Write(c.R);w.Write(c.A);}for(int y=size-1;y>=0;y--){byte[] row=new byte[maskStride];for(int x=0;x<size;x++)if(image.GetPixel(x,y).A==0)row[x/8]|=(byte)(0x80>>(x%8));w.Write(row);}w.Flush();return data.ToArray();}}
 static int Main(string[] args){if(args.Length!=1){Console.Error.WriteLine("Usage: CreateOpenDwellIcon <output-directory>");return 2;}string folder=Path.GetFullPath(args[0]);Directory.CreateDirectory(folder);int[] sizes={16,32,48,64,128,256};var images=new List<byte[]>();foreach(int size in sizes){using(var image=Draw(size))using(var stream=new MemoryStream()){if(size==256){image.Save(stream,ImageFormat.Png);images.Add(stream.ToArray());}else images.Add(DIB(image));if(size==256)image.Save(Path.Combine(folder,"icon-preview.png"),ImageFormat.Png);}}
 string path=Path.Combine(folder,"OpenDwell.ico");using(var file=new BinaryWriter(File.Create(path))){file.Write((ushort)0);file.Write((ushort)1);file.Write((ushort)sizes.Length);int offset=6+sizes.Length*16;for(int i=0;i<sizes.Length;i++){file.Write((byte)(sizes[i]==256?0:sizes[i]));file.Write((byte)(sizes[i]==256?0:sizes[i]));file.Write((byte)0);file.Write((byte)0);file.Write((ushort)1);file.Write((ushort)32);file.Write(images[i].Length);file.Write(offset);offset+=images[i].Length;}foreach(byte[] bytes in images)file.Write(bytes);}
 using(var reader=new BinaryReader(File.OpenRead(path))){if(reader.ReadUInt16()!=0||reader.ReadUInt16()!=1||reader.ReadUInt16()!=6)throw new Exception("Invalid icon header");for(int i=0;i<6;i++){int w=reader.ReadByte(),h=reader.ReadByte();reader.ReadByte();reader.ReadByte();reader.ReadUInt16();int depth=reader.ReadUInt16();int bytes=reader.ReadInt32(),offset=reader.ReadInt32();if((w==0?256:w)!=sizes[i]||(h==0?256:h)!=sizes[i]||depth!=32||offset+bytes>reader.BaseStream.Length)throw new Exception("Invalid icon entry");Console.WriteLine(sizes[i]+"x"+sizes[i]+(sizes[i]==256?": 32-bit PNG, ":": 32-bit DIB, ")+bytes+" bytes");}}
 using(var check=new Icon(path,32,32)){if(check.Width!=32||check.Height!=32)throw new Exception("Windows icon decode failed");using(var bitmap=check.ToBitmap())bitmap.Save(Path.Combine(folder,"icon-native-32.png"),ImageFormat.Png);}
 Console.WriteLine("Created and validated "+path);return 0;
 }
}


