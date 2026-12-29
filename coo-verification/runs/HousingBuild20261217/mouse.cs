                else if(p[0]=="panelmouse"){
                    if (_mouse==null) _mouse=InputSystem.AddDevice<Mouse>();
                    _mouse.MakeCurrent();
                    int wantX=int.Parse(p[1]), wantY=int.Parse(p[2]);
                    var cam=Camera.main; var coord=Vector2.zero; int count=0;
                    for(int x=0;x<Screen.width;x+=6) for(int y=0;y<Screen.height;y+=6){
                      var point=new Vector2(x,y);
                      if(_input.ZoneRenderer.ScreenToZoneCell(point,cam,out int cx,out int cy)&&cx==wantX&&cy==wantY){coord+=point;count++;}
                    }
                    if(count>0){
                      var pos=new MouseState{position=coord/count};
                      File.AppendAllText(Path.Combine(_dir,"pointer.txt"),wantX+","+wantY+" at "+pos.position+"\n");
                      InputSystem.QueueStateEvent(_mouse,pos);yield return null;yield return null;
                      InputSystem.QueueStateEvent(_mouse,pos.WithButton(MouseButton.Left));yield return null;
                      InputSystem.QueueStateEvent(_mouse,pos);yield return null;
                    } else File.AppendAllText(Path.Combine(_dir,"pointer.txt"),"missing "+wantX+","+wantY+"\n");
                }
                else if(p[0]=="heldbutton"){
                    if(_pad==null)_pad=InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent();yield return null;yield return null;
                    InputSystem.QueueStateEvent(_pad,new GamepadState().WithButton(GamepadButton.South));
                    yield return new WaitForSecondsRealtime(.70f);
                    InputSystem.QueueStateEvent(_pad,new GamepadState());yield return null;
                    yield return new WaitForSecondsRealtime(.25f);
                }
