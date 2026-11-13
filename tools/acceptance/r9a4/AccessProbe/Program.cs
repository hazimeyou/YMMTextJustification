using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

if (args.Length != 1) { Console.Error.WriteLine("Expected config path"); return 2; }
try {
 using var doc=JsonDocument.Parse(File.ReadAllText(args[0]));
 var results=new List<object>();
 foreach (var t in doc.RootElement.GetProperty("targets").EnumerateArray()) {
  string id=t.GetProperty("id").GetString() ?? "unknown", path=t.GetProperty("path").GetString() ?? "";
  if (string.IsNullOrWhiteSpace(path)) {results.Add(new {id,status="UNVERIFIED",reason="not configured"});continue;}
  try {
   if(!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\")) {results.Add(new {id,status="UNVERIFIED",reason="relative or network path"});continue;}
   string full=Path.GetFullPath(path); string? c=full; bool reparse=false;
   while(c!=null) { if ((File.GetAttributes(c)&FileAttributes.ReparsePoint)!=0) {reparse=true;break;} c=Path.GetDirectoryName(c); }
   if(reparse){results.Add(new {id,status="UNVERIFIED",reason="reparse point in path"});continue;}
   var attrs=File.GetAttributes(full); bool directory=(attrs&FileAttributes.Directory)!=0;
   var access=Probe.Check(full,directory); var parent=Path.GetDirectoryName(full); var parentAccess=parent is null ? null : Probe.Check(parent,true);
   results.Add(new {id,status="PARTIAL",objectType=directory?"directory":"file",dacl=access,parentDacl=parentAccess,method="Windows AccessCheck on owner/group/DACL with current process token",limitations="DACL-only; mandatory integrity, share, traversal, privileges, races and actual YMM4 writes unverified; results are not effective access or a safe boundary"});
  } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or Win32Exception or ArgumentException or NotSupportedException) {results.Add(new {id,status="UNVERIFIED",reason="metadata or access check unavailable",errorType=ex.GetType().Name});}
 }
 Console.WriteLine(JsonSerializer.Serialize(new {schemaVersion=1, timestampUtc=DateTimeOffset.UtcNow, checks=results})); return 0;
} catch(Exception ex) {Console.Error.WriteLine("BLOCKED: invalid config or access probe error: "+ex.GetType().Name);return 1;}

static class Probe {
 const uint Owner=1,Group=2,Dacl=4; const uint FileRead=0x120089, FileWrite=0x120116, FileExecute=0x1200A0, FileAll=0x1F01FF, Delete=0x10000, DeleteChild=0x40, WriteDac=0x40000, WriteOwner=0x80000;
 [StructLayout(LayoutKind.Sequential)] struct GenericMapping {public uint Read,Write,Execute,All;}
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool GetFileSecurity(string path,uint requested,byte[]? descriptor,uint length,out uint needed);
 [DllImport("advapi32.dll",SetLastError=true)] static extern bool DuplicateToken(SafeAccessTokenHandle token,int level,out SafeAccessTokenHandle duplicate);
 [DllImport("advapi32.dll",SetLastError=true)] static extern bool AccessCheck(byte[] descriptor,SafeAccessTokenHandle token,uint desired,ref GenericMapping mapping,byte[] privileges,ref uint privilegeLength,out uint granted,[MarshalAs(UnmanagedType.Bool)]out bool allowed);
 public static object Check(string path,bool directory) {
  GetFileSecurity(path,Owner|Group|Dacl,null,0,out uint needed); if(needed==0) throw new Win32Exception(Marshal.GetLastWin32Error());
  var sd=new byte[needed];if(!GetFileSecurity(path,Owner|Group|Dacl,sd,needed,out _))throw new Win32Exception(Marshal.GetLastWin32Error());
  using var identity=WindowsIdentity.GetCurrent(); if(!DuplicateToken(identity.AccessToken,2,out var token))throw new Win32Exception(Marshal.GetLastWin32Error());
  using(token) { var map=new GenericMapping {Read=FileRead,Write=FileWrite,Execute=FileExecute,All=FileAll};
   bool Allowed(uint mask) {var p=new byte[1024];uint length=(uint)p.Length;if(!AccessCheck(sd,token,mask,ref map,p,ref length,out _,out bool yes))throw new Win32Exception(Marshal.GetLastWin32Error());return yes;}
   return new {read=Allowed(FileRead),write=Allowed(FileWrite),modify=Allowed(FileRead|FileWrite|FileExecute|Delete),delete=Allowed(Delete),deleteChild=directory?(bool?)Allowed(DeleteChild):null,changePermissions=Allowed(WriteDac),takeOwnership=Allowed(WriteOwner)};
  }
 }
}
