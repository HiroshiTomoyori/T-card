using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;

// Limit parallel asset compression: the animation atlases can exceed Gradle's default heap.
public sealed class AndroidPackagingMemory : IPostGenerateGradleAndroidProject
{
    public int callbackOrder=>1000;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        var file=Path.Combine(Directory.GetParent(path).FullName,"gradle.properties");
        if(!File.Exists(file))return;
        string text=File.ReadAllText(file);
        text=Regex.Replace(text,@"(?m)^org\.gradle\.jvmargs=.*$","org.gradle.jvmargs=-Xmx6144M -XX:MaxMetaspaceSize=1024m");
        text=Regex.Replace(text,@"(?m)^org\.gradle\.parallel=.*$","org.gradle.parallel=false");
        text=Regex.Replace(text,@"(?m)^org\.gradle\.workers\.max=.*\r?\n?","");
        File.WriteAllText(file,text+"\norg.gradle.workers.max=2\n");
    }
}
