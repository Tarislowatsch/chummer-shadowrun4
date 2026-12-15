// Spike: names the migrated copy cannot resolve on its own.
// - in files without WinForms the migrator leaves GDI+ types on System.Drawing
global using Image = Majorsilence.Forms.Drawing.Image;
global using Graphics = Majorsilence.Forms.Drawing.Graphics;
global using Font = Majorsilence.Forms.Drawing.Font;
global using Bitmap = Majorsilence.Forms.Drawing.Bitmap;
global using FontStyle = Majorsilence.Forms.Drawing.FontStyle;
