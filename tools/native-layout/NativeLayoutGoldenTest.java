package com.riseon.ads.admobnative;

import com.google.gson.*;
import java.nio.file.*;
import java.lang.reflect.*;
import java.util.*;
import org.junit.*;
import org.junit.runner.RunWith;
import org.junit.runners.Parameterized;
import static org.junit.Assert.*;

@RunWith(Parameterized.class)
public final class NativeLayoutGoldenTest {
    private final JsonObject item, golden;
    public NativeLayoutGoldenTest(String id, JsonObject item, JsonObject golden) { this.item=item; this.golden=golden; }
    @Parameterized.Parameters(name="{0}") public static Collection<Object[]> cases() throws Exception {
        Path root=Paths.get(System.getProperty("native.layout.root", "."),"Core/Tests/NativeLayout");
        var inputs=JsonParser.parseString(Files.readString(root.resolve("cases.json"))).getAsJsonObject().getAsJsonArray("Cases");
        var outputs=JsonParser.parseString(Files.readString(root.resolve("golden.json"))).getAsJsonObject().getAsJsonArray("Cases");
        assertEquals(inputs.size(),outputs.size());
        var rows=new ArrayList<Object[]>(); var seen=new HashSet<String>();
        for(int i=0;i<inputs.size();i++) {
            var item=inputs.get(i).getAsJsonObject();var expected=outputs.get(i).getAsJsonObject();String id=item.get("Id").getAsString();
            assertTrue(seen.add(id)); assertEquals(id,expected.get("Id").getAsString()); rows.add(new Object[]{id,item,expected});
        }
        return rows;
    }
    @Test public void matchesEveryFieldAndRectEdge() throws Exception {
        var input=new Gson().fromJson(item.get("Input"),NativeLayout.NativeLayoutInput.class);
        var actual=NativeLayout.Layout(input,new FixedNativeTextMeasure());
        assertEquals("",golden.get("Error").getAsString());
        if(item.has("expected")&&!item.get("expected").isJsonNull()) assertEquals(item.get("expected").getAsBoolean(),actual.Renderable);
        compare(golden.getAsJsonObject("Output"),actual,"Output");
    }
    private static void compare(JsonObject expected,Object actual,String path) throws Exception {
        for(var entry:expected.entrySet()) {
            Field field=actual.getClass().getField(entry.getKey()); Object value=field.get(actual); String at=path+"."+entry.getKey();
            if(entry.getValue().isJsonObject()) {
                compare(entry.getValue().getAsJsonObject(),value,at);
                var rect=(NativeLayout.NativeRect)value; var e=entry.getValue().getAsJsonObject();
                assertEquals(at+".Right",e.get("X").getAsDouble()+e.get("W").getAsDouble(),rect.Right(),.01);
                assertEquals(at+".Bottom",e.get("Y").getAsDouble()+e.get("H").getAsDouble(),rect.Bottom(),.01);
            } else if(field.getType()==double.class) { assertTrue(at,Double.isFinite((double)value));assertEquals(at,entry.getValue().getAsDouble(),(double)value,.01); }
            else if(field.getType()==boolean.class) assertEquals(at,entry.getValue().getAsBoolean(),value);
            else if(field.getType()==int.class) assertEquals(at,entry.getValue().getAsInt(),value);
            else assertEquals(at,entry.getValue().getAsString(),value);
        }
    }
}
