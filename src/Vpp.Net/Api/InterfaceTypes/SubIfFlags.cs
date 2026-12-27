namespace Vpp.Net.Api;

/// <remarks>
/// vnet/interface_types.api (VPP 26.06)
/// <code>
/// typedef enum {
///     SUB_IF_API_FLAG_NO_TAGS = 1,
///     SUB_IF_API_FLAG_ONE_TAG = 2,
///     SUB_IF_API_FLAG_TWO_TAGS = 4,
///     SUB_IF_API_FLAG_DOT1AD = 8,
///     SUB_IF_API_FLAG_EXACT_MATCH = 16,
///     SUB_IF_API_FLAG_DEFAULT = 32,
///     SUB_IF_API_FLAG_OUTER_VLAN_ID_ANY = 64,
///     SUB_IF_API_FLAG_INNER_VLAN_ID_ANY = 128,
///     SUB_IF_API_FLAG_MASK_VNET = 254,
///     SUB_IF_API_FLAG_DOT1AH = 256,
/// } vl_api_sub_if_flags_t;
/// </code>
/// </remarks>
public enum SubIfFlags : uint
{
    /// <summary>SUB_IF_API_FLAG_NO_TAGS</summary>
    NoTags = 1,
    /// <summary>SUB_IF_API_FLAG_ONE_TAG</summary>
    OneTag = 2,
    /// <summary>SUB_IF_API_FLAG_TWO_TAGS</summary>
    TwoTags = 4,
    /// <summary>SUB_IF_API_FLAG_DOT1AD</summary>
    Dot1ad = 8,
    /// <summary>SUB_IF_API_FLAG_EXACT_MATCH</summary>
    ExactMatch = 16,
    /// <summary>SUB_IF_API_FLAG_DEFAULT</summary>
    Default = 32,
    /// <summary>SUB_IF_API_FLAG_OUTER_VLAN_ID_ANY</summary>
    OuterVlanIdAny = 64,
    /// <summary>SUB_IF_API_FLAG_INNER_VLAN_ID_ANY</summary>
    InnerVlanIdAny = 128,
    /// <summary>SUB_IF_API_FLAG_MASK_VNET</summary>
    MaskVnet = 254,
    /// <summary>SUB_IF_API_FLAG_DOT1AH</summary>
    Dot1ah = 256,
}
