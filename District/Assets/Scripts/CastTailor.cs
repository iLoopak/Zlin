using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;

public partial class District {
    Figure OdvozFigure(int index)=>CastFigure(index switch {
        0=>CastRole.Vlasta,1=>CastRole.Barina,2=>CastRole.Patrik,3=>CastRole.Hradil,
        _=>throw new System.ArgumentOutOfRangeException(nameof(index))
    });

    // Named figures share the existing walking and seated rig, not a second animator.
    Figure CastFigure(CastRole role)=>role switch {
        CastRole.Vojta=>Dress(Look.Courier,ochre,0),
        CastRole.Zanka=>Dress(Look.Server,0x353439,1,1.731f,.91f),
        CastRole.Jindra=>Dress(Look.Guest,0x253343,34,1.74f,1.19f,role),
        CastRole.Patrik=>Dress(Look.Guest,0x934734,18,1.88f,.955f,role),
        CastRole.Dagmar=>Dress(Look.Trench,0xb58a5d,39,1.6f,.96f,role),
        CastRole.Vlasta=>Dress(Look.Trench,0x76343a,28,1.62f,1.09f,role),
        CastRole.Barina=>Dress(Look.Guest,0x3c4047,31,1.77f,1.15f,role),
        CastRole.Hradil=>Dress(Look.Guest,0x232830,36,1.85f,1.18f,role),
        _=>throw new System.ArgumentOutOfRangeException(nameof(role))
    };
}
