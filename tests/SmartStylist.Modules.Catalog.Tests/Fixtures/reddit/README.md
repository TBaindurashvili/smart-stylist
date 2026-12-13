`frugalmalefashion-new.json` is written by hand in the shape of Reddit's Data API listing
(`GET https://oauth.reddit.com/r/frugalmalefashion/new?raw_json=1`): the cloud and the runners cannot read Reddit without
an approved app. Post ids, titles and links are made up. Replace it with a real saved response once the app is approved
(`dotnet run --project src/SmartStylist.Worker -- tips` logs what it read), keeping the cases the tests name.
