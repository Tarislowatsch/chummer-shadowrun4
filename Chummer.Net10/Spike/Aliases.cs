// Spike: names the migrated copy cannot resolve on its own.
// - in files without WinForms the migrator leaves GDI+ types on System.Drawing
// - SystemColors exists in System.Drawing and in Majorsilence.Forms
global using Image = Majorsilence.Forms.Drawing.Image;
global using Graphics = Majorsilence.Forms.Drawing.Graphics;
global using SystemColors = Majorsilence.Forms.SystemColors;
global using Font = Majorsilence.Forms.Drawing.Font;
global using Bitmap = Majorsilence.Forms.Drawing.Bitmap;
global using FontStyle = Majorsilence.Forms.Drawing.FontStyle;
