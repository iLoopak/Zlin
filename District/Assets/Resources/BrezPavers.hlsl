#ifndef ZLIN_BREZ_PAVING_INCLUDED
#define ZLIN_BREZ_PAVING_INCLUDED

// Art coordinates only. These frames are registered to BreznickaWalk.bytes,
// not to the render camera or to the triangulation of the ground.
static const float2 BrezKnee=float2(56.6124,-92.2548);
static const float2 BrezWest=float2(.75172597,-.65947560);
static const float2 BrezIn=float2(.78315111,.62183145);
static const float2 BrezOut=float2(.45290159,.89156051);
static const float2 BrezMitre=float2(.99969938,-.02451847);
static const float BrezRadius=46.77;
static const float BrezSweep=.42969908; // 63.07 - 38.45 degrees
static const float BrezHeaderWidth=.32;

float2 BrezLeft(float2 t){return float2(-t.y,t.x);}

struct BrezPaverCoordinates {
    float2 cell, span, scale, tangent;
    half3 tint;
};

BrezPaverCoordinates BrezPaving(float2 world){
    const float2 paverScale=float2(1/.60,1/.40);
    float2 local=world-BrezKnee;

    // One rigid, running-bond field for the straight approach.
    float2 west=float2(dot(local,BrezWest)+.25,dot(local,BrezLeft(BrezWest))+.20)*paverScale;
    float2 westSpan=fwidth(west);

    // Circular courses ease into a tangent straight. Row length is measured
    // at its own radius (not stretched to the centreline angle). Across one
    // 600 mm flag on this arc the difference from a chord is under 1 mm.
    float2 centre=BrezRadius*BrezLeft(BrezIn);
    float2 radial=local-centre;
    float2 exitOffset=local-(centre-BrezRadius*BrezLeft(BrezOut));
    float tail=dot(exitOffset,BrezOut);
    bool straight=tail>=0;
    float turn=straight?BrezSweep:atan2(dot(radial,BrezIn),-dot(radial,BrezLeft(BrezIn)));
    float radius=length(radial);
    float across=straight?dot(exitOffset,BrezLeft(BrezOut)):BrezRadius-radius;
    float row=floor((across+.20)*paverScale.y);
    float courseCentre=(row+.5)/paverScale.y-.20;
    float extension=max(0,tail);
    float2 east=float2((BrezRadius-courseCentre)*turn+extension+.14,across+.20)*paverScale;
    // Do not differentiate the per-course phase change: it is a brick
    // staggering boundary, not a minification spike along the joint.
    float2 eastSpan=fwidth(float2(BrezRadius*turn+extension,across)*paverScale);
    float2 eastTangent=straight?BrezOut:BrezLeft(radial/max(radius,.0001));

    // An actual transverse soldier course: one row of cut flags between
    // the two independently laid fields. No interpolation between grids.
    float side=dot(local,BrezMitre);
    float2 headerTangent=-BrezLeft(BrezMitre);
    float2 headerScale=float2(1/.41,1/BrezHeaderWidth);
    float2 header=float2(dot(local,headerTangent)+.14,side+BrezHeaderWidth*.5)*headerScale;
    float2 headerSpan=fwidth(header);

    BrezPaverCoordinates o;
    if(abs(side)<=BrezHeaderWidth*.5){
        o.cell=header;o.span=headerSpan;o.scale=headerScale;o.tangent=headerTangent;
        o.tint=half3(166,158,148)/255;
    }else if(side<0){
        o.cell=west;o.span=westSpan;o.scale=paverScale;o.tangent=BrezWest;
        o.tint=half3(182,172,168)/255;
    }else{
        o.cell=east;o.span=eastSpan;o.scale=paverScale;o.tangent=eastTangent;
        o.tint=half3(176,166,154)/255;
    }
    o.tint*=o.tint;
    return o;
}
#endif
