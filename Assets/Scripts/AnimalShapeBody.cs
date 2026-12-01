using System;
// Body selection deliberately has no HP/death gate: Animal Shapes remains on the corpse.
public sealed class AnimalShapeBody
{
 public sealed class Form
 {
  public int Size{get;}public int? BodyPounds{get;}
  public Form(int size,int? bodyPounds){if(size<0||size>3||bodyPounds.HasValue&&bodyPounds.Value<1)throw new ArgumentException("Invalid animal body");Size=size;BodyPounds=bodyPounds;}
 }
 public sealed class View
 {
  public string FormName{get;}public int Size{get;}public int Spaces=>Size<=2?1:Size==3?2:Size==4?3:4;public BodyWeight Weight{get;}public AnimalShapesSession Source{get;}
  public bool Shaped=>Source!=null;
  public View(int size,BodyWeight weight){if(size<0||size>5||weight==null)throw new ArgumentException("Invalid underlying body");Size=size;Weight=weight.Copy();FormName="";}
  internal View(string form,Form body,AnimalShapesSession source){FormName=form;Size=body.Size;Weight=new BodyWeight(body.BodyPounds,0);Source=source;}
 }
 public static bool Archive(RetainedRemains remains,View deathBody,View underlying,long now){if(remains==null||deathBody==null||underlying==null||!deathBody.Shaped||!deathBody.Source.Active(now))return false;var source=deathBody.Source;long generation=source.Generation;return remains.ArchiveAnimalForm(deathBody.FormName,deathBody.Size,deathBody.Weight,underlying.Size,underlying.Weight,source.Expires,at=>source.Generation==generation&&source.Active(at));}
 readonly AnimalShapesLayers layers;readonly Func<string,Form> body;
 public AnimalShapeBody(AnimalShapesLayers layers,Func<string,Form> body){this.layers=layers??throw new ArgumentNullException(nameof(layers));this.body=body??throw new ArgumentNullException(nameof(body));}
 public View ResolveVisible(int actor,object identity,long now,ShapeChangeLayer visible,Func<View> underlying){if(underlying==null)throw new ArgumentNullException(nameof(underlying));if(visible==null||visible.Kind!=ShapeChangeKind.AnimalShapes||visible.Actor!=actor||!ReferenceEquals(visible.Identity,identity)||!visible.Active(now))return underlying();var winner=layers.Resolve(actor,identity,now);if(winner==null||!ReferenceEquals(winner.Session,visible.Source)||winner.Form!=visible.Form||winner.Session.Find(actor,identity,now).AppliedOrder!=visible.AppliedOrder)return underlying();return Resolve(actor,identity,now,underlying);}
 public View Resolve(int actor,object identity,long now,Func<View> underlying){if(underlying==null)throw new ArgumentNullException(nameof(underlying));var winner=layers.Resolve(actor,identity,now);if(winner==null)return underlying();var form=body(winner.Form);if(form==null)throw new InvalidOperationException("Missing active beast body");return new View(winner.Form,form,winner.Session);}
}
