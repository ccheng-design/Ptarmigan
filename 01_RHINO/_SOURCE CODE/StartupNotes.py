#! python 2
# -*- coding: utf-8 -*-
"""Ptarmigan startup notes for Rhino. Runs with Rhino's RunPythonScript."""
import os
import re
import Rhino
import scriptcontext as sc
import Eto.Forms as F
import Eto.Drawing as D
from System import Environment, Uri, UriKind, Guid, DateTime
from System.IO import File, Directory
from System.Text import UTF8Encoding
from System.Diagnostics import Process, ProcessStartInfo
from System.Threading import Mutex

KEY = "Ptarmigan.StartupNotes.Window"
ROOT = os.path.join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Ptarmigan", "Rhino")
PATH = os.path.join(ROOT, "StartupNotes.txt")
ENC = UTF8Encoding(False)
URL = re.compile(r"""https?://[^\s<>"']+""", re.I)

def read(path):
    return File.ReadAllText(path, ENC) if File.Exists(path) else u""

def urls(text):
    seen = set()
    for match in URL.finditer(text):
        url = match.group().rstrip(".,;:!?")
        for left, right in [('(',')'),('[',']'),('{','}')]:
            while url.endswith(right) and url.count(right)>url.count(left):
                url = url[:-1]
        ok, uri = Uri.TryCreate(url, UriKind.Absolute)
        if ok and uri.Scheme in ("http","https") and uri.Host and url not in seen:
            seen.add(url)
            yield url

def browse(url):
    info = ProcessStartInfo(url)
    info.UseShellExecute = True
    Process.Start(info)

class Notes(F.Form):
    def __init__(self):
        path = PATH
        self.path = path
        self.Title = "Ptarmigan  |  Rhino notes"
        self.ClientSize = D.Size(560, 520)
        self.MinimumSize = D.Size(430, 375)
        self.Padding = D.Padding(18)
        self.Resizable = True
        self.last = read(path)
        self.editor = F.TextArea()
        self.editor.Wrap = True
        self.editor.Text = self.last
        self.links = F.Scrollable()
        self.links.Height = 102
        self.links.Border = getattr(F.BorderType, 'None')
        self.status = F.Label(Text="Saved locally" if self.last else "Ready")
        self.timer = F.UITimer()
        self.timer.Interval = 0.75
        self.timer.Elapsed += self.tick
        self.editor.TextChanged += self.changed
        self.Closing += self.closing
        self.Closed += self.closed
        title = F.Label(Text="Notes")
        title.Font = D.Font(D.SystemFont.Bold, 16)
        heading = F.Label(Text="Links")
        heading.Font = D.Font(D.SystemFont.Bold, 12)
        done = F.Button(Text="Done")
        done.Click += self.done
        save = F.Button(Text="Save now")
        save.Click += self.save_now
        reload_button = F.Button(Text="Reload")
        reload_button.Click += self.reload
        layout = F.DynamicLayout()
        layout.Spacing = D.Size(8, 9)
        layout.AddRow(title)
        layout.AddRow(F.Label(Text="Write a note or paste a web address. Changes save automatically."))
        layout.Add(self.editor, True, True)
        layout.AddRow(heading)
        layout.AddRow(self.links)
        layout.AddRow(self.status)
        footer = F.DynamicLayout()
        footer.Spacing = D.Size(8,0)
        footer.BeginHorizontal()
        footer.Add(reload_button)
        footer.Add(None, True, False)
        footer.Add(save)
        footer.Add(done)
        footer.EndHorizontal()
        layout.AddRow(footer)
        self.Content = layout
        self.refresh_links()

    def refresh_links(self):
        rows = F.DynamicLayout()
        rows.Spacing = D.Size(4,5)
        addresses = list(urls(self.editor.Text))
        if not addresses:
            rows.AddRow(F.Label(Text="Paste an https:// link in your notes to see it here."))
        for url in addresses:
            button = F.LinkButton()
            button.Text = url if len(url)<64 else url[:60]+u"..."
            button.ToolTip = url
            button.Click += lambda s,e,target=url: self.open_link(target)
            rows.AddRow(button, None)
        rows.AddRow(None)
        self.links.Content = rows

    def open_link(self,url):
        try:
            browse(url)
        except Exception as ex:
            F.MessageBox.Show(self, str(ex), "Could not open link")

    def changed(self,s,e):
        self.timer.Stop()
        self.status.Text = "Editing..."
        self.timer.Start()

    def tick(self,s,e):
        self.timer.Stop()
        self.save_now(s,e)

    def save_now(self,s,e):
        self.timer.Stop()
        self.refresh_links()
        text = self.editor.Text
        if text == self.last:
            self.status.Text = "No unsaved changes"
            return True
        lock = Mutex(False, "Local\\PtarmiganRhinoNotes")
        try:
            if not lock.WaitOne(500):
                self.status.Text = "File busy. Try Save now again."
                return False
            try:
                Directory.CreateDirectory(os.path.dirname(self.path))
                disk = read(self.path)
                if disk != self.last and disk != text:
                    copy = self.path + "." + Guid.NewGuid().ToString("N")[:8] + ".txt"
                    File.WriteAllText(copy, text, ENC)
                    self.path = copy
                    self.Title = "Rhino notes  |  Separate copy"
                    self.last = text
                    self.status.Text = "Another session edited the notes. Saved a separate copy."
                    F.MessageBox.Show(self, "Another window saved first. Your edits are safe here:\n"+copy+
                                      "\nReopen StartupNotes after closing to see the main notes.", "Saved a separate copy")
                    return True
                tmp = self.path + "." + Guid.NewGuid().ToString("N") + ".tmp"
                File.WriteAllText(tmp,text,ENC)
                if File.Exists(self.path):
                    File.Replace(tmp,self.path,self.path+".bak")
                else:
                    File.Move(tmp,self.path)
                self.last = text
                self.status.Text = "Saved locally at "+DateTime.Now.ToString("h:mm tt")
                return True
            finally:
                lock.ReleaseMutex()
        except Exception as ex:
            self.status.Text = "Save failed: "+str(ex)
            return False
        finally:
            lock.Dispose()

    def reload(self,s,e):
        if self.editor.Text != self.last:
            self.status.Text = "Save your changes before reloading."
            return
        self.last = read(self.path)
        self.editor.Text = self.last
        self.timer.Stop()
        self.refresh_links()
        self.status.Text = "Reloaded from disk"

    def done(self,s,e):
        self.Close()

    def closing(self,s,e):
        if self.editor.Text != self.last and not self.save_now(s,e):
            e.Cancel = True
            F.MessageBox.Show(self,self.status.Text,"Notes not saved")

    def closed(self,s,e):
        self.timer.Stop()
        self.timer.Dispose()
        if sc.sticky.get(KEY) is self:
            del sc.sticky[KEY]

def show_notes():
    form = sc.sticky.get(KEY)
    if form and form.Visible:
        form.BringToFront()
        form.Focus()
        return
    form = Notes()
    form.Owner = Rhino.UI.RhinoEtoApp.MainWindow
    sc.sticky[KEY] = form
    form.Show()
    form.BringToFront()
    form.editor.Focus()

if __name__ == "__main__":
    show_notes()

