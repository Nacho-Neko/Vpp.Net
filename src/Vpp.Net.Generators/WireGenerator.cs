using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Vpp.Net.Generators;

/// <summary>
/// 给标了 [VppType] / [VppMessage] 的 DTO 生成线上编码:字段(自动属性或字段)按声明顺序紧排,
/// 一个字段怎么排只看它的 C# 类型和 [VppFixed] / [VppVector].不认识的类型在生成的代码里留一条 #error.
/// </summary>
[Generator]
public sealed class WireGenerator : IIncrementalGenerator
{
    private const string Wire = "global::Vpp.Net.IVppWire";
    private const string Writer = "global::Vpp.Net.WireWriter";
    private const string Reader = "global::Vpp.Net.WireReader";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        foreach (var attribute in new[] { "Vpp.Net.VppTypeAttribute", "Vpp.Net.VppMessageAttribute" })
        {
            var sources = context.SyntaxProvider.ForAttributeWithMetadataName(
                attribute,
                static (node, _) => node is TypeDeclarationSyntax,
                static (target, _) => Emit((INamedTypeSymbol)target.TargetSymbol, target.Attributes[0]));
            context.RegisterSourceOutput(sources, static (output, source) => output.AddSource(source.Hint, source.Text));
        }
    }

    private static (string Hint, string Text) Emit(INamedTypeSymbol type, AttributeData attribute)
    {
        var self = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var interfaces = new List<string> { $"{Wire}<{self}>" };
        var members = new StringBuilder();
        var modifier = type.IsValueType ? "readonly " : "";

        var fields = type.GetMembers().OfType<IFieldSymbol>()
            .Where(f => !f.IsStatic && !f.IsConst)
            .Select(f => Layout(f.AssociatedSymbol ?? f, f.Type))
            .ToList();

        if (attribute.ConstructorArguments.Length == 2)
        {
            var name = (string)attribute.ConstructorArguments[0].Value!;
            var id = $"{name}_{(uint)attribute.ConstructorArguments[1].Value!:x8}";
            if (name.EndsWith("_reply") || name.EndsWith("_details"))
            {
                // 回复的 retval 一般紧跟在 context 后面,DTO 里不列;个别消息把它放在别的字段后面,那就在 DTO 里按位置列出来.
                var retval = name.EndsWith("_details") ? "retval = 0; return ReadFields(ref r);"
                    : fields.Any(f => f.Name == "Retval") ? "var reply = ReadFields(ref r); retval = reply.Retval; return reply;"
                    : "retval = r.I32(); return ReadFields(ref r);";
                interfaces.Add($"global::Vpp.Net.IVppReply<{self}>");
                members.AppendLine($"    static string global::Vpp.Net.IVppReply<{self}>.Id => \"{id}\";").AppendLine();
                if (attribute.NamedArguments.FirstOrDefault(a => a.Key == "ClientIndex").Value.Value is true)
                    members.AppendLine($"    static bool global::Vpp.Net.IVppReply<{self}>.HasClientIndex => true;").AppendLine();
                members.AppendLine($"    static {self} global::Vpp.Net.IVppReply<{self}>.ReadReply(ref {Reader} r, out int retval)")
                    .AppendLine($"    {{ {retval} }}").AppendLine();
            }
            else
            {
                interfaces.Add(Named(attribute, "Reply") is { } reply ? $"global::Vpp.Net.IVppRequest<{reply}>"
                    : Named(attribute, "Details") is { } details ? $"global::Vpp.Net.IVppDump<{details}>"
                    : "global::Vpp.Net.IVppRequest");
                members.AppendLine($"    {modifier}string global::Vpp.Net.IVppMessage.Id => \"{id}\";").AppendLine();
            }
        }

        var size = new List<string>();
        var fixedSize = 0;
        var write = new StringBuilder();
        var read = new StringBuilder();
        foreach (var field in fields)
        {
            // 个数字段默认紧挨在数组前面;标了 Before 的在那个字段前面.
            foreach (var vector in fields.Where(v => v.CountSize is not null && (v.CountBefore ?? v.Name) == field.Name))
            {
                var (method, cast, readCount) = vector.CountSize switch
                {
                    1 => ("U8", "byte", "r.U8()"),
                    2 => ("U16", "ushort", "r.U16()"),
                    _ => ("U32", "uint", "checked((int)r.U32())"),
                };
                fixedSize += vector.CountSize!.Value;
                write.AppendLine($"        w.{method}(checked(({cast})({vector.Name}?.Length ?? 0)));");
                read.AppendLine($"        int {Count(vector.Name)} = {readCount};");
            }

            fixedSize += field.FixedSize;
            if (field.Size is not null)
                size.Add(field.Size);
            write.AppendLine($"        {field.Write}");
            read.AppendLine($"        var {Local(field.Name)} = {field.Read};");
        }

        if (fixedSize > 0 || size.Count == 0)
            size.Insert(0, fixedSize.ToString());

        members.AppendLine($"    {modifier}int {Wire}.Size => {string.Join(" + ", size)};").AppendLine();
        members.AppendLine($"    {modifier}void {Wire}.Write(ref {Writer} w)").AppendLine("    {").Append(write).AppendLine("    }").AppendLine();
        members.AppendLine($"    static {self} {Wire}<{self}>.Read(ref {Reader} r) => ReadFields(ref r);").AppendLine();
        members.AppendLine($"    private static {self} ReadFields(ref {Reader} r)").AppendLine("    {").Append(read)
            .AppendLine($"        return new() {{ {string.Join(", ", fields.Select(f => $"{f.Name} = {Local(f.Name)}"))} }};")
            .AppendLine("    }");

        var kind = (type.IsRecord, type.IsValueType) switch
        {
            (true, true) => "record struct",
            (true, false) => "record",
            (false, true) => "struct",
            _ => "class",
        };
        var text = $$"""
            // <auto-generated/>
            #nullable enable

            namespace {{type.ContainingNamespace.ToDisplayString()}};

            partial {{kind}} {{type.Name}} : {{string.Join(", ", interfaces)}}
            {
            {{members.ToString().TrimEnd()}}
            }

            """;
        return ($"{type.ToDisplayString().Replace('<', '_').Replace('>', '_')}.g.cs", text);
    }

    private static string Local(string name) => $"__{name}";

    private static string Count(string name) => $"__{name}Count";

    private static string? Named(AttributeData attribute, string name)
        => attribute.NamedArguments.FirstOrDefault(a => a.Key == name).Value.Value is ITypeSymbol type
            ? type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            : null;

    /// <summary>一个字段在线上怎么排.</summary>
    /// <param name="fixedSize">固定占多少字节.</param>
    /// <param name="size">另外随内容变的那部分怎么算.</param>
    /// <param name="countSize">变长数组的个数字段有几个字节;不是变长数组就是 null.</param>
    /// <param name="countBefore">个数字段排在哪个字段前面;null 是紧挨在数组自己前面.</param>
    private sealed class Field(
        string name, int fixedSize, string? size, string write, string read, int? countSize = null, string? countBefore = null)
    {
        public string Name { get; } = name;
        public int FixedSize { get; } = fixedSize;
        public string? Size { get; } = size;
        public string Write { get; } = write;
        public string Read { get; } = read;
        public int? CountSize { get; } = countSize;
        public string? CountBefore { get; } = countBefore;
    }

    private static Field Layout(ISymbol member, ITypeSymbol type)
    {
        var name = member.Name;
        var fixedLength = Attribute(member, "VppFixedAttribute")?.ConstructorArguments[0].Value as int?;
        var vector = Attribute(member, "VppVectorAttribute");

        if (Primitive(type) is var (method, bytes, cast))
        {
            return type.TypeKind == TypeKind.Enum
                ? new Field(name, bytes, null, $"w.{method}(({cast}){name});", $"({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})r.{method}()")
                : new Field(name, bytes, null, $"w.{method}({name});", $"r.{method}()");
        }

        if (type.SpecialType == SpecialType.System_String)
        {
            return fixedLength is { } length
                ? new Field(name, length, null, $"w.String({name}, {length});", $"r.String({length})")
                : new Field(name, 4, $"global::System.Text.Encoding.UTF8.GetByteCount({name} ?? \"\")", $"w.String({name});", "r.String()");
        }

        if (type is IArrayTypeSymbol { ElementType: var element })
        {
            var isBytes = element.SpecialType == SpecialType.System_Byte;
            var item = element.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var primitive = isBytes ? null : Primitive(element);

            if (fixedLength is { } length && primitive is null)
            {
                return isBytes
                    ? new Field(name, length, null, $"w.Bytes({name}, {length});", $"r.Bytes({length})")
                    : new Field(name, 0, $"{length} * {Writer}.SizeOf(default({item}))", $"w.Items<{item}>({name}, {length});", $"r.Items<{item}>({length})");
            }

            if (vector?.ConstructorArguments[0].Value is 1 or 2 or 4)
            {
                var countSize = (int)vector.ConstructorArguments[0].Value!;
                var before = vector.NamedArguments.FirstOrDefault(a => a.Key == "Before").Value.Value as string;
                var count = Count(name);
                return isBytes
                    ? new Field(name, 0, $"({name}?.Length ?? 0)", $"w.Bytes({name});", $"r.Bytes({count})", countSize, before)
                    : primitive is var (many, width, _)
                        ? new Field(name, 0, $"{width} * ({name}?.Length ?? 0)", $"w.{many}s({name});", $"r.{many}s({count})", countSize, before)
                        : new Field(name, 0, $"{Writer}.SizeOf<{item}>({name})", $"w.Items<{item}>({name});", $"r.Items<{item}>({count})", countSize, before);
            }

            return Unsupported(name, type);
        }

        if (type.TypeKind is TypeKind.Struct or TypeKind.Class)
        {
            var nested = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            return new Field(name, 0, $"{Writer}.SizeOf({name})", $"w.Write({name});", $"r.Read<{nested}>()");
        }

        return Unsupported(name, type);
    }

    private static AttributeData? Attribute(ISymbol member, string name)
        => member.GetAttributes().FirstOrDefault(a => a.AttributeClass?.Name == name);

    private static Field Unsupported(string name, ITypeSymbol type)
    {
        var error = $"\n#error Vpp.Net.Generators: 不知道 {name} ({type.ToDisplayString()}) 在线上怎么排;数组要标 [VppFixed] 或 [VppVector]\n";
        return new Field(name, 0, null, error, $"default!{error}");
    }

    /// <summary>基本类型和枚举:读写方法名,字节数,枚举的底层类型.</summary>
    private static (string Method, int Bytes, string Cast)? Primitive(ITypeSymbol type)
    {
        var special = type is INamedTypeSymbol { EnumUnderlyingType: { } underlying } ? underlying.SpecialType : type.SpecialType;
        return special switch
        {
            SpecialType.System_Boolean => ("Bool", 1, "bool"),
            SpecialType.System_Byte => ("U8", 1, "byte"),
            SpecialType.System_SByte => ("I8", 1, "sbyte"),
            SpecialType.System_UInt16 => ("U16", 2, "ushort"),
            SpecialType.System_Int16 => ("I16", 2, "short"),
            SpecialType.System_UInt32 => ("U32", 4, "uint"),
            SpecialType.System_Int32 => ("I32", 4, "int"),
            SpecialType.System_UInt64 => ("U64", 8, "ulong"),
            SpecialType.System_Int64 => ("I64", 8, "long"),
            SpecialType.System_Double => ("F64", 8, "double"),
            _ => null,
        };
    }
}
